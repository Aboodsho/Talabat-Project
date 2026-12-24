using System.Data;
using System.Text;
using System.Text.Json;
using Domain.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Data;

public static class StoreCatalogSeeder
{
    private sealed class CatalogSeedDocument
    {
        public CatalogSeedMeta Meta { get; set; } = new();
        public List<CategorySeed> Categories { get; set; } = [];
        public List<ProductSeed> Products { get; set; } = [];
    }

    private sealed class CatalogSeedMeta
    {
        public int CategoryCount { get; set; }
        public int ProductCount { get; set; }
    }

    private sealed class CategorySeed
    {
        public string Id { get; set; } = "";
        public string? ParentId { get; set; }
        public int Level { get; set; }
        public string Name { get; set; } = "";
    }

    private sealed class ProductSeed
    {
        public string Id { get; set; } = "";
        public string CategoryId { get; set; } = "";
        public string Name { get; set; } = "";
        public string ProductType { get; set; } = "";
        public decimal Price { get; set; }
        public decimal? CompareAtPrice { get; set; }
        public string ImageUrl { get; set; } = "";
        public List<string> Colors { get; set; } = [];
        public List<string> Sizes { get; set; } = [];
        public string? Description { get; set; }
    }

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var environment = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
        var path = Path.Combine(environment.ContentRootPath, "Data", "fashion-catalog.seed.json");
        await using var stream = File.OpenRead(path);
        var seed = await JsonSerializer.DeserializeAsync<CatalogSeedDocument>(stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, cancellationToken)
            ?? throw new InvalidDataException("The fashion catalog seed file is empty or invalid.");

        if (seed.Categories.Count != seed.Meta.CategoryCount || seed.Products.Count != seed.Meta.ProductCount)
            throw new InvalidDataException("The fashion catalog seed counts do not match its metadata.");

        var existingCategories = await db.Categories.IgnoreQueryFilters().ToListAsync(cancellationToken);
        var categoryIds = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in seed.Categories.OrderBy(category => category.Level))
        {
            Guid? parentId = null;
            if (item.ParentId is not null)
            {
                if (!categoryIds.TryGetValue(item.ParentId, out var mappedParent))
                    throw new InvalidDataException($"Category '{item.Id}' references an unknown parent.");
                parentId = mappedParent;
            }

            var category = existingCategories.FirstOrDefault(candidate =>
                candidate.ParentCategoryId == parentId &&
                candidate.Name.Equals(item.Name, StringComparison.OrdinalIgnoreCase));

            if (category is null)
            {
                category = new Category(item.Name);
                db.Categories.Add(category);
                existingCategories.Add(category);
            }
            else if (category.IsDeleted)
            {
                category.Restore();
            }

            category.SetTreePosition(parentId, seed.Categories.IndexOf(item));
            categoryIds.Add(item.Id, category.Id);
        }

        var activeCategoryIds = categoryIds.Values.ToHashSet();
        foreach (var category in existingCategories)
        {
            if (!activeCategoryIds.Contains(category.Id) && !category.IsDeleted)
                category.Delete();
        }

        await db.SaveChangesAsync(cancellationToken);

        // Resume partial imports safely: the previous all-or-nothing guard skipped
        // the entire catalog whenever even one product already existed.
        var existingProducts = await db.Products.IgnoreQueryFilters()
            .Include(product => product.Images)
            .ToListAsync(cancellationToken);
        var productsByKey = new Dictionary<string, Product>(StringComparer.OrdinalIgnoreCase);
        foreach (var product in existingProducts)
        {
            if (!product.CategoryId.HasValue) continue;
            productsByKey.TryAdd(ProductKey(product.CategoryId.Value, product.Name), product);
        }

        var importedProductCount = 0;
        var importedProductIds = new HashSet<Guid>();
        foreach (var item in seed.Products)
        {
            if (!categoryIds.TryGetValue(item.CategoryId, out var categoryId))
                throw new InvalidDataException($"Product '{item.Id}' references an unknown category.");
            if (item.Price <= 0 || string.IsNullOrWhiteSpace(item.ImageUrl))
                throw new InvalidDataException($"Product '{item.Id}' has an invalid price or image.");

            var key = ProductKey(categoryId, item.Name);
            if (productsByKey.TryGetValue(key, out var product))
            {
                if (product.IsDeleted) product.Restore();
                if (!product.IsActive) product.Activate();
                if (product.CategoryId != categoryId) product.AssignCategory(categoryId);
                product.SetName(item.Name);
                product.UpdateDescription(item.Description);
                product.SetPrice(item.Price);
                product.SetCompareAtPrice(item.CompareAtPrice);
                product.SetCatalogFacets(BuildFacets(item));
                var image = product.Images.FirstOrDefault(existingImage => existingImage.IsMain)
                    ?? product.Images.FirstOrDefault();
                if (image is null) product.AddImage(item.ImageUrl, isMain: true);
                else image.SetUrl(item.ImageUrl);
            }
            else
            {
                product = new Product(item.Name, item.Description, item.Price, stockQuantity: 10, categoryId: categoryId, compareAtPrice: item.CompareAtPrice);
                product.SetCatalogFacets(BuildFacets(item));
                product.AddImage(item.ImageUrl, isMain: true);
                productsByKey.Add(key, product);
                db.Products.Add(product);
            }

            importedProductIds.Add(product.Id);
            importedProductCount++;
        }

        foreach (var product in existingProducts)
        {
            if (!importedProductIds.Contains(product.Id) && !product.IsDeleted)
            {
                product.Delete();
                product.Deactivate();
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        var activeCategoryCount = await db.Categories.CountAsync(cancellationToken);
        var activeProductCount = await db.Products.CountAsync(cancellationToken);
        if (activeCategoryCount != seed.Categories.Count || activeProductCount != seed.Products.Count)
            throw new InvalidDataException($"Catalog counts after import were {activeCategoryCount} categories and {activeProductCount} products; expected {seed.Categories.Count} and {seed.Products.Count}.");

        await transaction.CommitAsync(cancellationToken);
        Console.WriteLine($"Catalog import complete: {activeCategoryCount} categories, {activeProductCount} products.");
    }

    private static IEnumerable<string> BuildFacets(ProductSeed product)
    {
        if (!string.IsNullOrWhiteSpace(product.ProductType))
            yield return $"type:{FacetValue(product.ProductType)}";
        foreach (var color in product.Colors.Where(value => !string.IsNullOrWhiteSpace(value)))
            yield return $"color:{FacetValue(color)}";
        foreach (var size in product.Sizes.Where(value => !string.IsNullOrWhiteSpace(value)))
            yield return $"size:{FacetValue(size)}";
        if (product.CompareAtPrice.HasValue && product.CompareAtPrice.Value > product.Price)
            yield return "sale:yes";
    }

    private static string FacetValue(string value)
    {
        var result = new StringBuilder(value.Length);
        foreach (var character in value.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character)) result.Append(character);
            else if (result.Length > 0 && result[^1] != '-') result.Append('-');
        }
        return result.ToString().Trim('-');
    }

    private static string ProductKey(Guid categoryId, string name) => $"{categoryId:N}|{name.Trim()}";
}
