using FluentValidation;

namespace Service.Features.Addresses
{
    /// One place for the field rules, shared by Add and Update.
    /// Limits match UserAddressConfiguration (50 / 200 / 100 / 100 / 20 / 100).
    internal static class AddressValidationRules
    {
        public static IRuleBuilderOptions<T, string> ValidLabel<T>(this IRuleBuilder<T, string> rule)
            => rule.NotEmpty().MaximumLength(50);

        public static IRuleBuilderOptions<T, string> ValidStreet<T>(this IRuleBuilder<T, string> rule)
            => rule.NotEmpty().MaximumLength(200);

        public static IRuleBuilderOptions<T, string> ValidCity<T>(this IRuleBuilder<T, string> rule)
            => rule.NotEmpty().MaximumLength(100);

        public static IRuleBuilderOptions<T, string> ValidCountry<T>(this IRuleBuilder<T, string> rule)
            => rule.NotEmpty().MaximumLength(100);

        public static IRuleBuilderOptions<T, string?> ValidState<T>(this IRuleBuilder<T, string?> rule)
            => rule.MaximumLength(100);

        public static IRuleBuilderOptions<T, string?> ValidPostalCode<T>(this IRuleBuilder<T, string?> rule)
            => rule.MaximumLength(20);
    }
}
