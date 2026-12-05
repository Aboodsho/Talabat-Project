using Domain.Entities;

namespace Service.DTOs.Addresses
{
    public sealed record UserAddressDto(
        Guid Id,
        string Label,
        string Street,
        string City,
        string? State,
        string? PostalCode,
        string Country,
        bool IsDefault,
        DateTime CreatedAt);

    public static class UserAddressMapping
    {
        public static UserAddressDto ToDto(this UserAddress a)
            => new(a.Id, a.Label, a.Street, a.City, a.State, a.PostalCode, a.Country, a.IsDefault, a.CreatedAt);
    }
}
