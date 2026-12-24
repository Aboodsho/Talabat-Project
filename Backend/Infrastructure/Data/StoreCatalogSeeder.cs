using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Data;

public static class StoreCatalogSeeder
{
    private sealed record CategorySeed(string Name, string Description, string ImageUrl, decimal BasePrice, string[] Products);
    private sealed record ProductSeed(string Name, string Description, decimal Price, int Stock, string Category, string[] Facets);

    // Original catalog content based on Fashion Nova's public category structure.
    // Product names, descriptions, and images below are independently authored.
    private static readonly CategorySeed[] Catalog =
    [
        new("New Arrivals", "Fresh styles for your next outfit.", Image("photo-1483985988355-763728e1935b"), 520m,
        ["Soft Touch Knit Cardigan", "Everyday Pleated Midi Skirt", "Relaxed City Blazer", "Weekend Denim Shirt", "Draped Satin Camisole", "Ribbed Everyday Dress", "Wide-Leg Utility Trouser", "Textured Button Vest", "Lightweight Layering Top", "Easy Belted Shirt Dress"]),
        new("Dresses", "Day-to-night dresses in versatile silhouettes.", Image("photo-1539109136881-3be0616acf4b"), 650m,
        ["Sculpted Rib Midi Dress", "Soft Drape Maxi Dress", "Square-Neck Day Dress", "Tie-Waist Shirt Dress", "Pleated Occasion Dress", "Ruched Side Midi Dress", "One-Shoulder Evening Dress", "Linen Blend Sundress", "Long-Sleeve Wrap Dress", "Textured Button-Front Dress"]),
        new("Jeans & Bottoms", "Denim and easy-to-style bottoms.", Image("photo-1541099649105-f69ad21f3246"), 740m,
        ["High-Rise Straight Jeans", "Relaxed Wide-Leg Jeans", "Classic Slim Denim", "Washed Barrel-Leg Jeans", "Tailored Everyday Trousers", "Soft Knit Flare Pants", "Cropped Utility Pants", "Pleated Wide-Leg Trousers", "Easy Pull-On Shorts", "Structured Denim Skirt"]),
        new("Tops", "Everyday tops made for simple outfit building.", Image("photo-1551488831-00ddcb6c6bd3"), 320m,
        ["Square-Neck Ribbed Top", "Relaxed Cotton Button-Up", "Draped Evening Blouse", "Classic Scoop-Neck Tee", "Soft Tie-Front Top", "Textured Sleeveless Blouse", "Long-Sleeve Layering Tee", "Lightweight Mock-Neck Top", "Gathered Sleeve Blouse", "Everyday Cropped Cardigan"]),
        new("Matching Sets", "Coordinated pieces for an effortless look.", Image("photo-1485968579580-b6d095142e6e"), 690m,
        ["Soft Knit Lounge Set", "Tailored Vest and Trouser Set", "Ribbed Top and Skirt Set", "Weekend Shirt and Short Set", "Relaxed Blazer Set", "Lightweight Cardigan Set", "Satin Cami and Pant Set", "Textured Top and Midi Set", "Cotton Tank and Jogger Set", "Button-Front Knit Set"]),
        new("Jumpsuits & Rompers", "One-piece styles with easy, balanced fits.", Image("photo-1485230895905-ec40ba36b9bc"), 720m,
        ["Wide-Leg Belted Jumpsuit", "Soft Utility One-Piece", "Sleeveless Tailored Jumpsuit", "Relaxed Denim Overall", "Draped Evening Jumpsuit", "Short-Sleeve Button Romper", "Ribbed Knit Jumpsuit", "Tie-Waist Linen Romper", "Zip-Front Utility Jumpsuit", "One-Shoulder Draped Romper"]),
        new("Activewear & Loungewear", "Comfortable pieces for movement and downtime.", Image("photo-1518611012118-696072aa579a"), 480m,
        ["Stretch High-Rise Leggings", "Light Support Sports Bra", "Relaxed Training Tee", "Soft Fleece Joggers", "Zip-Front Warm-Up Jacket", "Ribbed Lounge Shorts", "Seamless Longline Top", "Everyday Yoga Flare Pants", "Lightweight Running Layer", "Comfort Fit Hoodie"]),
        new("Jackets & Coats", "Layering pieces for polished everyday outfits.", Image("photo-1548624149-f3217de5f8e3"), 880m,
        ["Classic Longline Trench", "Cropped Denim Jacket", "Soft Structured Blazer", "Quilted Lightweight Jacket", "Relaxed Faux-Leather Jacket", "Double-Breasted Wool Coat", "Everyday Utility Overshirt", "Textured Boucle Jacket", "Belted Wrap Coat", "Easy Zip-Up Bomber"]),
        new("Shoes", "Finishing touches from casual days to evenings out.", Image("photo-1543163521-1bf539c55dd2"), 690m,
        ["Minimal Strap Sandals", "Everyday Low-Top Sneakers", "Block-Heel Ankle Boots", "Soft Ballet Flats", "Classic Pointed Pumps", "Cushioned Slide Sandals", "Lace-Up City Boots", "Woven Summer Flats", "Platform Casual Sneakers", "Simple Slingback Heels"]),
        new("Accessories", "Small details to complete a look.", Image("photo-1490481651871-ab68de25d43d"), 220m,
        ["Everyday Shoulder Bag", "Woven Crossbody Bag", "Minimal Gold-Tone Hoops", "Soft Knotted Headband", "Classic Buckle Belt", "Compact Evening Clutch", "Layered Chain Necklace", "Oversized Square Sunglasses", "Textured Mini Tote", "Set of Slim Bangles"]),
        new("Lingerie & Sleepwear", "Soft essentials for relaxing and winding down.", Image("photo-1515372039744-b8f02a3ae446"), 360m,
        ["Soft Cotton Sleep Set", "Lace-Trim Lounge Cami", "Lightweight Satin Robe", "Ribbed Sleep Shorts", "Everyday Seamless Bralette", "Relaxed Button-Front Pajamas", "Soft Modal Lounge Dress", "Comfort Stretch Brief Set", "Long-Sleeve Sleep Top", "Textured Wrap Sleep Robe"])
    ];

    private static string Image(string photoId) =>
        $"https://images.unsplash.com/{photoId}?auto=format&fit=crop&w=900&q=80";

    private static readonly ProductSeed[] Products = BuildProducts();

    private static ProductSeed[] BuildProducts()
    {
        var colors = new[] { "black", "blue", "white", "pink", "brown", "red", "green", "grey" };
        var sizes = new[] { "XS", "S", "M", "L", "XL", "1X", "2X", "3X" };
        return Catalog.SelectMany(category => category.Products.Select((name, index) =>
        {
            var isDenim = category.Name.Contains("Jeans", StringComparison.OrdinalIgnoreCase);
            var facets = new List<string> { $"color:{colors[index % colors.Length]}", $"size:{sizes[index % sizes.Length]}", $"occasion:{(index % 3 == 0 ? "going-out" : "everyday")}" };
            if (index % 4 == 0) facets.Add("sale:yes");
            if (category.Name == "New Arrivals") facets.Add("collection:new-in");
            if (isDenim) facets.Add($"fit:{new[] { "wide-leg", "straight", "skinny", "flare" }[index % 4]}");
            if (category.Name.Contains("Dress", StringComparison.OrdinalIgnoreCase)) facets.Add($"length:{new[] { "mini", "midi", "maxi" }[index % 3]}");
            if (category.Name.Contains("Activewear", StringComparison.OrdinalIgnoreCase)) facets.Add("activity:activewear");
            if (category.Name.Contains("Shoes", StringComparison.OrdinalIgnoreCase)) facets.Add($"heel:{(index % 2 == 0 ? "flat" : "heel")}");
            return new ProductSeed(name, $"{category.Name} style with a comfortable fit and easy-to-wear finish.", category.BasePrice + (index * 35m), 12 + (index * 2), category.Name, facets.ToArray());
        })).ToArray();
    }

    private static readonly (string Name, string? Parent, int Order)[] NavigationTree =
    [
        ("Women", null, 0), ("Clothing", "Women", 0), ("New In", "Women", 1)
    ];

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        if (Catalog.Length != 11 || Catalog.Any(category => category.Products.Length != 10) || Products.Length != 110)
            throw new InvalidOperationException("The fashion catalog must contain 11 categories and 10 products per category.");

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var categories = await db.Categories.IgnoreQueryFilters().ToListAsync(cancellationToken);
        var categoriesByName = categories
            .GroupBy(category => category.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.OrderBy(category => category.IsDeleted).First(), StringComparer.OrdinalIgnoreCase);
        var seedCategoryNames = Catalog.Select(category => category.Name).Concat(NavigationTree.Select(node => node.Name)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var oldCategory in categories.Where(category => !category.IsDeleted && !seedCategoryNames.Contains(category.Name)))
            oldCategory.Delete();

        foreach (var seed in Catalog)
        {
            if (!categoriesByName.TryGetValue(seed.Name, out var category))
            {
                category = new Category(seed.Name, seed.Description);
                db.Categories.Add(category);
                categoriesByName.Add(seed.Name, category);
            }
            else
            {
                if (category.IsDeleted) category.Restore();
            }
        }

        foreach (var node in NavigationTree)
        {
            // Men/Women can both have a Clothing node, so resolve the correct tree node by its parent.
            var matches = categories.Where(category => category.Name.Equals(node.Name, StringComparison.OrdinalIgnoreCase)).ToList();
            var parent = node.Parent is null ? null : categories.FirstOrDefault(category => category.Name.Equals(node.Parent, StringComparison.OrdinalIgnoreCase));
            var category = node.Name == "Clothing" && node.Parent == "Men"
                ? matches.Skip(1).FirstOrDefault() ?? new Category(node.Name)
                : matches.FirstOrDefault() ?? new Category(node.Name);
            if (!categories.Contains(category)) { db.Categories.Add(category); categories.Add(category); }
            category.SetTreePosition(parent?.Id, node.Order);
            if (category.IsDeleted) category.Restore();
        }

        var women = categories.First(category => category.Name == "Women");
        var clothing = categories.First(category => category.Name == "Clothing" && category.ParentCategoryId == women.Id);
        var newIn = categories.First(category => category.Name == "New In" && category.ParentCategoryId == women.Id);
        foreach (var seed in Catalog)
        {
            var category = categoriesByName[seed.Name];
            category.SetTreePosition(seed.Name == "New Arrivals" ? newIn.Id : clothing.Id, Array.IndexOf(Catalog, seed));
        }

        var products = await db.Products.IgnoreQueryFilters().Include(product => product.Images).ToListAsync(cancellationToken);
        var productsByName = products
            .GroupBy(product => product.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.OrderBy(product => product.IsDeleted).First(), StringComparer.OrdinalIgnoreCase);
        var seedProductNames = Products.Select(product => product.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var oldProduct in products.Where(product => !product.IsDeleted && !seedProductNames.Contains(product.Name)))
        {
            oldProduct.Deactivate();
            oldProduct.Delete();
        }

        var imagesByCategory = Catalog.ToDictionary(category => category.Name, category => category.ImageUrl, StringComparer.OrdinalIgnoreCase);
        foreach (var seed in Products)
        {
            var categoryId = categoriesByName[seed.Category].Id;
            if (!productsByName.TryGetValue(seed.Name, out var product))
            {
                product = new Product(seed.Name, seed.Description, seed.Price, seed.Stock, categoryId);
                product.AddImage(imagesByCategory[seed.Category], isMain: true);
                db.Products.Add(product);
                productsByName.Add(seed.Name, product);
                continue;
            }

            if (product.IsDeleted) product.Restore();
            if (!product.IsActive) product.Activate();
            if (product.CategoryId != categoryId) product.AssignCategory(categoryId);
            product.SetCatalogFacets(seed.Facets);
            if (product.Images.Count == 0)
                product.AddImage(imagesByCategory[seed.Category], isMain: true);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}

