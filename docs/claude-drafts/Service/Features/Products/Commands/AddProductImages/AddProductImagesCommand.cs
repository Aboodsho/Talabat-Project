using Core.Results;
using FluentValidation;
using MediatR;
using Service.Common;
using Service.Interfaces;

namespace Service.Features.Products.Commands.AddProductImages
{
    public sealed record AddProductImagesCommand(Guid ProductId, IReadOnlyList<ImageUpload> Images) : IRequest<Result<IReadOnlyList<string>>>;

    public sealed class AddProductImagesCommandValidator : AbstractValidator<AddProductImagesCommand>
    {
        public AddProductImagesCommandValidator()
        {
            RuleFor(x => x.ProductId).NotEmpty();
            RuleFor(x => x.Images).NotEmpty();
            RuleFor(x => x.Images.Count).LessThanOrEqualTo(ImageRules.MaxImagesPerProduct);
            RuleForEach(x => x.Images).Must(i => i.Length > 0 && i.Length <= ImageRules.MaxBytes)
                .WithMessage($"Each image must be between 1 byte and {ImageRules.MaxBytes / 1024 / 1024} MB.");
        }
    }

    // ASSUMPTION: uow.Products.GetByIdAsync(id, ct) returns a tracked Product with its Images loaded (adjust to your repo).
    // Product.Images is assumed to be IReadOnlyCollection with a Count.
    public sealed class AddProductImagesCommandHandler(IUnitOfWork uow, IFileStorage storage)
        : IRequestHandler<AddProductImagesCommand, Result<IReadOnlyList<string>>>
    {
        public async Task<Result<IReadOnlyList<string>>> Handle(AddProductImagesCommand request, CancellationToken ct)
        {
            var product = await uow.Products.GetByIdAsync(request.ProductId, ct);
            if (product is null) return Result<IReadOnlyList<string>>.Failure("Product not found.");

            if (product.Images.Count + request.Images.Count > ImageRules.MaxImagesPerProduct)
                return Result<IReadOnlyList<string>>.Failure($"A product can have at most {ImageRules.MaxImagesPerProduct} images.");

            var extensions = new List<string>();
            foreach (var img in request.Images)
            {
                var ext = ImageRules.DetectExtension(img.Content);
                if (ext is null)
                    return Result<IReadOnlyList<string>>.Failure($"'{img.FileName}' is not a valid JPEG, PNG or WebP image.");
                extensions.Add(ext);
            }

            var saved = new List<string>();
            try
            {
                var hasMain = product.Images.Any(i => i.IsMain);
                for (var i = 0; i < request.Images.Count; i++)
                {
                    var url = await storage.SaveAsync(request.Images[i].Content, extensions[i], "products", ct);
                    saved.Add(url);
                    product.AddImage(url, isMain: !hasMain && i == 0);   // first image becomes main only if none exists
                }
                await uow.SaveChangesAsync(ct);
            }
            catch
            {
                foreach (var url in saved) await storage.DeleteAsync(url, CancellationToken.None);
                throw;
            }

            return Result<IReadOnlyList<string>>.Success(saved);
        }
    }
}
