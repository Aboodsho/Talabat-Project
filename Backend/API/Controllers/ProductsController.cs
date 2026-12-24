using Infrastructure.Data;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Service.Features.Products;

namespace API.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly ISender _sender;
    private readonly AppDbContext _db;

    public ProductsController(ISender sender, AppDbContext db)
    {
        _sender = sender;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetProducts([FromQuery] GetProductsQuery query, CancellationToken ct)
    {
        var result = await _sender.Send(query, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [HttpGet("facets")]
    public async Task<IActionResult> GetFacets(CancellationToken ct)
    {
        var catalogs = await _db.Products.AsNoTracking()
            .Where(product => product.IsActive)
            .Select(product => product.CatalogFacets)
            .ToListAsync(ct);

        var groups = new Dictionary<string, SortedDictionary<string, string>>(StringComparer.Ordinal)
        {
            ["size"] = new(StringComparer.Ordinal),
            ["color"] = new(StringComparer.Ordinal),
            ["type"] = new(StringComparer.Ordinal),
            ["sale"] = new(StringComparer.Ordinal)
        };

        foreach (var catalog in catalogs)
        foreach (var facet in catalog.Split('|', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = facet.IndexOf(':');
            if (separator <= 0 || separator == facet.Length - 1) continue;
            var key = facet[..separator];
            if (!groups.TryGetValue(key, out var options)) continue;
            var value = facet[(separator + 1)..];
            options[value] = key == "sale" && value == "yes" ? "On sale" :
                string.Join(' ', value.Split('-', StringSplitOptions.RemoveEmptyEntries)
                    .Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
        }

        var labels = new Dictionary<string, string>
        {
            ["size"] = "Size",
            ["color"] = "Color",
            ["type"] = "Product type",
            ["sale"] = "Sale"
        };
        return Ok(groups.Where(group => group.Value.Count > 0).Select(group => new
        {
            key = group.Key,
            label = labels[group.Key],
            options = group.Value.Select(option => new { label = option.Value, value = $"{group.Key}:{option.Key}" })
        }));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new GetProductByIdQuery { Id = id }, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }
}