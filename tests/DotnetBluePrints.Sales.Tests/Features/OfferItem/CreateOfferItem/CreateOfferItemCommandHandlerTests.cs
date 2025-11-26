using System;
using System.Threading;
using System.Threading.Tasks;
using DotnetBlueprints.Sales.Application.Features.OfferItem.Create;
using DotnetBlueprints.Sales.Application.Interfaces;
using DotnetBlueprints.Sales.Domain.Entities;
using DotnetBlueprints.Sales.Infrastructure.Persistence;
using DotnetBlueprints.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace DotnetBlueprints.Sales.Tests.Features.OfferItem.CreateOfferItem;

public class CreateOfferItemCommandHandlerTests
{
    private readonly SalesDbContext _realContext;
    private readonly Mock<ISalesDbContext> _dbMock;
    private readonly Mock<ILogger<CreateOfferItemCommandHandler>> _loggerMock;
    private readonly CreateOfferItemCommandHandler _handler;

    public CreateOfferItemCommandHandlerTests()
    {
        var options = new DbContextOptionsBuilder<SalesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _realContext = new SalesDbContext(options);

        _dbMock = new Mock<ISalesDbContext>();

        // ISalesDbContext -> gerçek DbContext’e delege
        _dbMock.SetupGet(x => x.Offers)
            .Returns(_realContext.Offers);

        _dbMock.SetupGet(x => x.OfferItems)
            .Returns(_realContext.OfferItems);

        _dbMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken ct) => _realContext.SaveChangesAsync(ct));

        _loggerMock = new Mock<ILogger<CreateOfferItemCommandHandler>>();

        _handler = new CreateOfferItemCommandHandler(_dbMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_Should_Throw_NotFound_When_Offer_Does_Not_Exist()
    {
        // Arrange
        var command = new CreateOfferItemCommand
        {
            OfferId = Guid.NewGuid(),
            Name = "Test Item",
            Quantity = 1,
            UnitPrice = 100m
        };

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);

        _dbMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_Create_OfferItem_When_Offer_Exists()
    {
        // Arrange
        var offerId = Guid.NewGuid();

        var offer = CreateOffer(offerId);
        _realContext.Offers.Add(offer);
        await _realContext.SaveChangesAsync();

        var command = new CreateOfferItemCommand
        {
            OfferId = offerId,
            Name = "Kasko Sigortası",
            Quantity = 2,
            UnitPrice = 1500m
        };

        // Act
        var itemId = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, itemId);

        var createdItem = await _realContext.OfferItems
            .FirstOrDefaultAsync(i => i.Id == itemId);

        Assert.NotNull(createdItem);
        Assert.Equal(command.OfferId, createdItem!.OfferId);
        Assert.Equal(command.Name, createdItem.Name);
        Assert.Equal(command.Quantity, createdItem.Quantity);
        Assert.Equal(command.UnitPrice, createdItem.UnitPrice);

        _dbMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // --- Helper ---

    private static Offer CreateOffer(Guid id)
    {
        // Eğer Offer için düzgün bir ctor'un varsa onu kullan:
        //
        // var offer = new Offer("Test Offer", ...);
        // offer.Id = id;
        // return offer;
        //
        // yoksa quick & dirty reflection:

        var type = typeof(Offer);
        var offer = (Offer)Activator.CreateInstance(type, nonPublic: true)!;

        var idProp = type.GetProperty("Id");
        idProp?.SetValue(offer, id);

        return offer;
    }
}