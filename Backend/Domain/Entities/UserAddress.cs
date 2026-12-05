using Domain.Exceptions;

namespace Domain.Entities
{
    /// A saved address in the user's address book ("Your Addresses").
    /// Aggregate root: it has its own lifetime, separate from any Order.
    /// An Order never points to this row: at checkout the address is COPIED into OrderShippingAddress,
    /// so editing or deleting a saved address never changes an old order.
    public class UserAddress : BaseEntity
    {
        public const int MaxPerUser = 10;

        public Guid UserId { get; private set; }
        public string Label { get; private set; } = default!;      // "Home", "Work"...
        public string Street { get; private set; } = default!;
        public string City { get; private set; } = default!;
        public string? State { get; private set; }
        public string? PostalCode { get; private set; }
        public string Country { get; private set; } = default!;
        public bool IsDefault { get; private set; }

        private UserAddress() { }

        public UserAddress(
            Guid userId, string label, string street, string city,
            string? state, string? postalCode, string country, bool isDefault = false)
        {
            if (userId == Guid.Empty)
                throw new DomainException("address.user_required", "User is required.");

            UserId = userId;
            IsDefault = isDefault;
            Update(label, street, city, state, postalCode, country);
        }

        public void Update(string label, string street, string city, string? state, string? postalCode, string country)
        {
            if (string.IsNullOrWhiteSpace(label))
                throw new DomainException("address.label_required", "Label is required.");
            if (string.IsNullOrWhiteSpace(street))
                throw new DomainException("address.street_required", "Street is required.");
            if (string.IsNullOrWhiteSpace(city))
                throw new DomainException("address.city_required", "City is required.");
            if (string.IsNullOrWhiteSpace(country))
                throw new DomainException("address.country_required", "Country is required.");

            Label = label.Trim();
            Street = street.Trim();
            City = city.Trim();
            State = string.IsNullOrWhiteSpace(state) ? null : state.Trim();
            PostalCode = string.IsNullOrWhiteSpace(postalCode) ? null : postalCode.Trim();
            Country = country.Trim();
            MarkAsUpdated();
        }

        public void MarkAsDefault()
        {
            IsDefault = true;
            MarkAsUpdated();
        }

        public void ClearDefault()
        {
            IsDefault = false;
            MarkAsUpdated();
        }
    }
}
