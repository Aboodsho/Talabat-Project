using FluentValidation;

namespace Service.Features.Addresses.Commands.UpdateAddress
{
    public sealed class UpdateAddressCommandValidator : AbstractValidator<UpdateAddressCommand>
    {
        public UpdateAddressCommandValidator()
        {
            RuleFor(x => x.Id).NotEmpty();
            RuleFor(x => x.Label).ValidLabel();
            RuleFor(x => x.Street).ValidStreet();
            RuleFor(x => x.City).ValidCity();
            RuleFor(x => x.State).ValidState();
            RuleFor(x => x.PostalCode).ValidPostalCode();
            RuleFor(x => x.Country).ValidCountry();
        }
    }
}
