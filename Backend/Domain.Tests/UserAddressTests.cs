using Domain.Entities;
using Domain.Tests.Helpers;
using Xunit;

namespace Domain.Tests;

public class UserAddressTests
{
    private static UserAddress Valid(bool isDefault = false)
        => new(Guid.NewGuid(), "Home", "12 Tahrir St", "Cairo", "Cairo", "11511", "Egypt", isDefault);

    [Fact]
    public void Ctor_Valid_SetsProperties()
    {
        var userId = Guid.NewGuid();

        var a = new UserAddress(userId, "Home", "12 Tahrir St", "Cairo", "Cairo", "11511", "Egypt", isDefault: true);

        Assert.Equal(userId, a.UserId);
        Assert.Equal("Home", a.Label);
        Assert.Equal("12 Tahrir St", a.Street);
        Assert.Equal("Cairo", a.City);
        Assert.Equal("Egypt", a.Country);
        Assert.True(a.IsDefault);
    }

    [Fact]
    public void Ctor_TrimsValues_AndBlankOptionalsBecomeNull()
    {
        var a = new UserAddress(Guid.NewGuid(), "  Work ", "  1 Main St ", " Giza ", "   ", "", " Egypt ");

        Assert.Equal("Work", a.Label);
        Assert.Equal("1 Main St", a.Street);
        Assert.Equal("Giza", a.City);
        Assert.Null(a.State);
        Assert.Null(a.PostalCode);
        Assert.Equal("Egypt", a.Country);
    }

    [Fact]
    public void Ctor_EmptyUser_Throws()
        => DomainAssert.Throws("address.user_required",
            () => new UserAddress(Guid.Empty, "Home", "St", "City", null, null, "Egypt"));

    [Theory]
    [InlineData("", "St", "City", "Egypt", "address.label_required")]
    [InlineData("Home", " ", "City", "Egypt", "address.street_required")]
    [InlineData("Home", "St", "", "Egypt", "address.city_required")]
    [InlineData("Home", "St", "City", "  ", "address.country_required")]
    public void Ctor_MissingRequiredField_Throws(string label, string street, string city, string country, string code)
        => DomainAssert.Throws(code, () => new UserAddress(Guid.NewGuid(), label, street, city, null, null, country));

    [Fact]
    public void Update_Valid_ChangesFieldsAndMarksUpdated()
    {
        var a = Valid();

        a.Update("Work", "5 Nile St", "Alexandria", null, null, "Egypt");

        Assert.Equal("Work", a.Label);
        Assert.Equal("5 Nile St", a.Street);
        Assert.Equal("Alexandria", a.City);
        Assert.NotNull(a.UpdatedAt);
    }

    [Fact]
    public void Update_Invalid_ThrowsAndKeepsOldValues()
    {
        var a = Valid();

        DomainAssert.Throws("address.street_required", () => a.Update("Home", " ", "Cairo", null, null, "Egypt"));

        Assert.Equal("12 Tahrir St", a.Street);
    }

    [Fact]
    public void MarkAsDefault_And_ClearDefault_Toggle()
    {
        var a = Valid();

        a.MarkAsDefault();
        Assert.True(a.IsDefault);

        a.ClearDefault();
        Assert.False(a.IsDefault);
    }
}
