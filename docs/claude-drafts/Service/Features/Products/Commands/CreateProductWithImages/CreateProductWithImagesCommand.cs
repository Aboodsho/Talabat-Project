using Core.Results;
using Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Service.Common;
using Service.Interfaces;

namespace Service.Features.Products.Commands.CreateProductWithImages
{
    public sealed record CreateProductWithImagesCommand(
        string Name,
        string Description,
        decimal Price,
        int Stock,
        Guid CategoryId,
        IReadOnlyList<ImageUpload> Images,
        int MainImageIndex = 0) : IRequest<Result<Guid>>;

    public sealed class CreateProductWithImagesCommandValidator : AbstractValidator<CreateProductWithImagesCommand>
    {
        public CreateProductWithImagesCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
            RuleFor(x => x.Price).GreaterThan(0);
            RuleFor(x => x.Stock).GreaterThanOrEqualTo(0);
            RuleFor(x => x.CategoryId).NotEmpty();

            RuleFor(x => x.Images.Count)
                .LessThanOrEqualTo(ImageRules.MaxImagesPerProduct)
                .WithMessage($"Maximum {ImageRules.MaxImagesPerProduct} images.");

            RuleForEach(x => x.Images).Must(i => i.Length > 0 && i.Length <= ImageRules.MaxBytes)
                .WithMessage($"Each image must be between 1 byte and {ImageRules.MaxBytes / 1024 / 1024} MB.");

            RuleFor(x => x.MainImageIndex)
                .Must((c, i) => c.Images.Count == 0 ? i == 0 : i >= 0 && i < c.Images.Count)
                .WithMessage("MainImageIndex is out of range.");
        }
    }

    // ASSUMPTIONS (adjust names to your code): IUnitOfWork has Products (AddAsync) and Categories (GetByIdAsync), SaveChangesAsync(ct).
    public sealed class CreateProductWithImagesCommandHandler(
        IUnitOfWork uow,
        IFileStorage storage,
        ILogger<CreateProductWithImagesCommandHandler> logger)
        : IRequestHandler<CreateProductWithImagesCommand, Result<Guid>>
    {
        public async Task<Result<Guid>> Handle(CreateProductWithImagesCommand request, CancellationToken ct)
        {
            if (await uow.Categories.GetByIdAsync(request.CategoryId, ct) is null)
                return Result<Guid>.Failure("Category not found.");

            // 1) validate EVERYTHING before touching the disk
            var extensions = new List<string>();
            foreach (var img in request.Images)
            {
                var ext = ImageRules.DetectExtension(img.Content);
                if (ext is null)
                    return Result<Guid>.Failure($"'{img.FileName}' is not a valid JPEG, PNG or WebP image.");
                extensions.Add(ext);
            }

            var product = new Product(request.Name.Trim(), request.Description.Trim(), request.Price, request.Stock, request.CategoryId);

            // 2) save files, remember them so we can undo if the DB fails
            var saved = new List<string>();
            try
            {
                for (var i = 0; i < request.Images.Count; i++)
                {
                    var url = await storage.SaveAsync(request.Images[i].Content, extensions[i], "products", ct);
                    saved.Add(url);
                    product.AddImage(url, isMain: i == request.MainImageIndex);
                }

                await uow.Products.AddAsync(product, ct);
                await uow.SaveChangesAsync(ct);
            }
            catch
            {
                // no orphan files when the DB (or a disk write) fails
                foreach (var url in saved) await storage.DeleteAsync(url, CancellationToken.None);
                throw;
            }

            logger.LogInformation("Product {ProductId} created with {Count} images", product.Id, saved.Count);
            return Result<Guid>.Success(product.Id);
        }
    }
}
