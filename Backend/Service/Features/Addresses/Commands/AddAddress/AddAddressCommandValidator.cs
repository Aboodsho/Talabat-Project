using FluentValidation;

namespace Service.Features.Addresses.Commands.AddAddress
{
    public sealed class AddAddressCommandValidator : AbstractValidator<AddAddressCommand>
    {
        public AddAddressCommandValidator()
        {
            RuleFor(x => x.Label).ValidLabel();
            RuleFor(x => x.Street).ValidStreet();
            RuleFor(x => x.City).ValidCity();
            RuleFor(x => x.State).ValidState();
            RuleFor(x => x.PostalCode).ValidPostalCode();
            RuleFor(x => x.Country).ValidCountry();
        }
    }
}
