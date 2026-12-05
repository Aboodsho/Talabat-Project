using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service.Features.Addresses.Commands.AddAddress;
using Service.Features.Addresses.Commands.DeleteAddress;
using Service.Features.Addresses.Commands.SetDefaultAddress;
using Service.Features.Addresses.Commands.UpdateAddress;
using Service.Features.Addresses.Queries.GetMyAddresses;

namespace API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/addresses")]
    public sealed class AddressesController(ISender sender) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetMine(CancellationToken ct)
        {
            var result = await sender.Send(new GetMyAddressesQuery(), ct);
            return Ok(result.Value);
        }

        [HttpPost]
        public async Task<IActionResult> Add([FromBody] AddAddressCommand command, CancellationToken ct)
        {
            var result = await sender.Send(command, ct);
            return result.IsSuccess
                ? CreatedAtAction(nameof(GetMine), new { id = result.Value }, new { id = result.Value })
                : BadRequest(new { error = result.Error });
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAddressCommand command, CancellationToken ct)
        {
            // the route id wins over any id in the body
            var result = await sender.Send(command with { Id = id }, ct);
            return result.IsSuccess ? NoContent() : NotFound(new { error = result.Error });
        }

        [HttpPost("{id:guid}/set-default")]
        public async Task<IActionResult> SetDefault(Guid id, CancellationToken ct)
        {
            var result = await sender.Send(new SetDefaultAddressCommand(id), ct);
            return result.IsSuccess ? NoContent() : NotFound(new { error = result.Error });
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            var result = await sender.Send(new DeleteAddressCommand(id), ct);
            return result.IsSuccess ? NoContent() : NotFound(new { error = result.Error });
        }
    }
}
