using Core.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Service.Common;
using Service.Features.Products.Commands.AddProductImages;
using Service.Features.Products.Commands.CreateProductWithImages;

namespace API.Controllers
{
    [ApiController]
    [Route("api/admin/products")]   // same prefix as the existing AdminProductsController: fine, the actions have different sub-routes
    [Authorize(Roles = Roles.Admin)]
    public sealed class AdminProductImagesController(ISender sender) : ControllerBase
    {
        public sealed class CreateProductForm
        {
            [FromForm(Name = "name")] public string Name { get; set; } = "";
            [FromForm(Name = "description")] public string Description { get; set; } = "";
            [FromForm(Name = "price")] public decimal Price { get; set; }
            [FromForm(Name = "stock")] public int Stock { get; set; }
            [FromForm(Name = "categoryId")] public Guid CategoryId { get; set; }
            [FromForm(Name = "mainImageIndex")] public int MainImageIndex { get; set; }
            [FromForm(Name = "images")] public IFormFileCollection? Images { get; set; }
        }

        // 8 images x 5 MB + the text fields
        private const long MaxRequestBytes = 8 * 5 * 1024 * 1024 + 1024 * 1024;

        /// POST api/admin/products/with-images   (multipart/form-data)
        /// Separate route on purpose: your existing AdminProductsController keeps its JSON Create untouched.
        [HttpPost("with-images")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxRequestBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
        public async Task<IActionResult> Create([FromForm] CreateProductForm form, CancellationToken ct)
        {
            var uploads = ToUploads(form.Images);
            var result = await sender.Send(new CreateProductWithImagesCommand(
                form.Name, form.Description, form.Price, form.Stock, form.CategoryId, uploads, form.MainImageIndex), ct);

            if (!result.IsSuccess) return BadRequest(new { error = result.Error });
            return Created($"/api/products/{result.Value}", new { id = result.Value });
        }

        /// POST api/admin/products/{id}/images   (multipart/form-data, field "images")
        [HttpPost("{id:guid}/images")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxRequestBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
        public async Task<IActionResult> AddImages(Guid id, [FromForm(Name = "images")] IFormFileCollection images, CancellationToken ct)
        {
            var result = await sender.Send(new AddProductImagesCommand(id, ToUploads(images)), ct);
            if (!result.IsSuccess) return BadRequest(new { error = result.Error });
            return Ok(new { urls = result.Value });
        }

        // IFormFile.OpenReadStream() is seekable (buffered), so the Service can read the magic bytes then rewind.
        private static List<ImageUpload> ToUploads(IFormFileCollection? files)
            => (files ?? new FormFileCollection())
                .Select(f => new ImageUpload(f.OpenReadStream(), f.FileName, f.Length))
                .ToList();
    }
}
