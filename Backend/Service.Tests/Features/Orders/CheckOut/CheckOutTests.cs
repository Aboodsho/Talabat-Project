using Core.Interfaces;
using Domain.Entities;
using NSubstitute;
using Service.Features.Orders.Commands.CheckOut;
using Service.Interfaces;

namespace Service.Tests.Features.Orders.CheckOut;

public sealed class CheckOutTests
{
    [Fact]
    public async Task Handle_WithSavedAddress_CopiesAddressToOrder()
    {
        var userId = Guid.NewGuid();
        var address = new UserAddress(userId, "Home", "12 Main St", "Cairo", "Cairo", "12345", "Egypt");
        var (handler, uow, cart, product) = CreateHandler(userId, address);
        Order? savedOrder = null;
        uow.Orders.AddAsync(Arg.Do<Order>(order => savedOrder = order), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var result = await handler.Handle(new checkOutCommand(null, null, null, null, null, address.Id), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(savedOrder);
        Assert.Equal(address.Street, savedOrder.ShippingAddress.Street);
        Assert.Equal(address.City, savedOrder.ShippingAddress.City);
        Assert.Equal(address.State, savedOrder.ShippingAddress.State);
        Assert.Equal(address.PostalCode, savedOrder.ShippingAddress.PostalCode);
        Assert.Equal(address.Country, savedOrder.ShippingAddress.Country);
        await uow.Addresses.Received(1).GetByIdForUserAsync(address.Id, userId, Arg.Any<CancellationToken>());
        await uow.SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithAddressNotOwnedByUser_ReturnsNotFound()
    {
        var userId = Guid.NewGuid();
        var (handler, uow, _, _) = CreateHandler(userId, null);

        var result = await handler.Handle(new checkOutCommand(null, null, null, null, null, Guid.NewGuid()), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("Address not found.", result.Error);
        await uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithManualAddress_KeepsExistingBehavior()
    {
        var userId = Guid.NewGuid();
        var (handler, uow, _, _) = CreateHandler(userId, null);
        Order? savedOrder = null;
        uow.Orders.AddAsync(Arg.Do<Order>(order => savedOrder = order), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var result = await handler.Handle(new checkOutCommand("  1 Main St ", " Cairo ", null, null, " Egypt "), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("1 Main St", savedOrder!.ShippingAddress.Street);
        Assert.Equal("Cairo", savedOrder.ShippingAddress.City);
        Assert.Equal("Egypt", savedOrder.ShippingAddress.Country);
        await uow.Addresses.DidNotReceive().GetByIdForUserAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Validator_RequiresExactlyOneAddressSource()
    {
        var validator = new checkOutCommandValidator();

        Assert.True(validator.Validate(new checkOutCommand("Street", "City", null, null, "Country")).IsValid);
        Assert.True(validator.Validate(new checkOutCommand(null, null, null, null, null, Guid.NewGuid())).IsValid);
        Assert.False(validator.Validate(new checkOutCommand(null, null, null, null, null)).IsValid);
        Assert.False(validator.Validate(new checkOutCommand("Street", "City", null, null, "Country", Guid.NewGuid())).IsValid);
    }

    private static (checkOutCommandHandler Handler, IUnitOfWork Uow, Cart Cart, Product Product) CreateHandler(
        Guid userId, UserAddress? address)
    {
        var uow = Substitute.For<IUnitOfWork>();
        var currentUser = Substitute.For<ICurrentUserService>();
        var cartRepository = Substitute.For<ICartRepository>();
        var productRepository = Substitute.For<IProdcutRepository>();
        var orderRepository = Substitute.For<IOrderRepository>();
        var addressRepository = Substitute.For<IUserAddressRepository>();
        var cart = new Cart(userId);
        var product = new Product("Test", null, 10m, 5, null);
        cart.AddCartItem(product.Id, 1, product.StockQuantity);

        currentUser.UserId.Returns(userId);
        cartRepository.GetByCustomerIdAsync(userId, Arg.Any<CancellationToken>()).Returns(cart);
        productRepository.GetByIdsTrackedAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new[] { product });
        addressRepository.GetByIdForUserAsync(Arg.Any<Guid>(), userId, Arg.Any<CancellationToken>())
            .Returns(address);
        orderRepository.AddAsync(Arg.Any<Order>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        uow.Carts.Returns(cartRepository);
        uow.Products.Returns(productRepository);
        uow.Orders.Returns(orderRepository);
        uow.Addresses.Returns(addressRepository);
        uow.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        return (new checkOutCommandHandler(uow, currentUser), uow, cart, product);
    }
}
