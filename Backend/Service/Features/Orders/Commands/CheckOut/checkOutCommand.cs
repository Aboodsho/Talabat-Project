using Core.Results;
using MediatR;

namespace Service.Features.Orders.Commands.CheckOut
{
    public sealed record checkOutCommand(
        string? street, string? City, string? state, string? PostalCode, string? Country,
        Guid? AddressId = null)
        :IRequest<Result<Guid>>;
    
}
