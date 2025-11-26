using DotnetBlueprints.Sales.Application.Features.OfferItem.Update;
using DotnetBlueprints.Sales.Infrastructure.Persistence;
using DotnetBlueprints.SharedKernel.Audit;
using DotnetBlueprints.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace DotnetBlueprints.Sales.Tests.Features.OfferItem.UpdateOfferItem;

public class UpdateOfferItemCommandHandlerTests
{
    private readonly SalesDbContext _context;
    private readonly Mock<IAuditHistoryRepository> _auditRepoMock;
    private readonly UpdateOfferItemCommandHandler _handler;

    public UpdateOfferItemCommandHandlerTests()
    {
        var options = new DbContextOptionsBuilder<SalesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new SalesDbContext(options);

        _auditRepoMock = new Mock<IAuditHistoryRepository>();

        // SalesDbContext'in ISalesDbContext implemente ettiğini varsayıyoruz
        _handler = new UpdateOfferItemCommandHandler(_context, _auditRepoMock.Object);
    }

    [Fact]
    public async Task Handle_Should_Throw_NotFound_When_OfferItem_Does_Not_Exist()
    {
        // Arrange
        var command = new UpdateOfferItemCommand
        {
            OfferItemId = Guid.NewGuid(),
            Name = "New Name",
            Quantity = 5,
            UnitPrice = 200m,
            UpdatedBy = "tester"
        };

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task Handle_Should_Update_All_Provided_Fields_And_Save()
    {
        // Arrange
        var offerId = Guid.NewGuid();

        var offerItem = new DotnetBlueprints.Sales.Domain.Entities.OfferItem(
            name: "Old Name",
            quantity: 1,
            unitPrice: 100m,
            offerId: offerId
        );

        _context.OfferItems.Add(offerItem);
        await _context.SaveChangesAsync();

        var command = new UpdateOfferItemCommand
        {
            OfferItemId = offerItem.Id,
            Name = "Updated Name",
            Quantity = 10,
            UnitPrice = 250m,
            UpdatedBy = "tester-user"
        };

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var updated = await _context.OfferItems.FirstAsync(x => x.Id == offerItem.Id);

        Assert.Equal("Updated Name", updated.Name);
        Assert.Equal(10, updated.Quantity);
        Assert.Equal(250m, updated.UnitPrice);
        Assert.Equal("tester-user", updated.UpdatedBy);
        Assert.NotEqual(default, updated.UpdatedDate);

        // İstersen audit için de en az 1 kere Add çağrılmış mı diye bakabilirsin.
        // AuditHistory tipinin adını kendi shared kernel'ine göre düzeltirsin.
        // _auditRepoMock.Verify(x => x.Add(It.IsAny<AuditHistory>()), Times.AtLeastOnce());
    }

    [Fact]
    public async Task Handle_Should_Update_Only_Quantity_When_Only_Quantity_Is_Provided()
    {
        // Arrange
        var offerId = Guid.NewGuid();

        var offerItem = new DotnetBlueprints.Sales.Domain.Entities.OfferItem(
            name: "Old Name",
            quantity: 2,
            unitPrice: 300m,
            offerId: offerId
        );

        _context.OfferItems.Add(offerItem);
        await _context.SaveChangesAsync();

        var originalName = offerItem.Name;
        var originalPrice = offerItem.UnitPrice;

        var command = new UpdateOfferItemCommand
        {
            OfferItemId = offerItem.Id,
            Name = null,              // name güncellenmesin
            Quantity = 5,             // sadece quantity değişsin
            UnitPrice = null,         // price güncellenmesin
            UpdatedBy = "partial-update"
        };

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var updated = await _context.OfferItems.FirstAsync(x => x.Id == offerItem.Id);

        Assert.Equal(originalName, updated.Name);
        Assert.Equal(5, updated.Quantity);
        Assert.Equal(originalPrice, updated.UnitPrice);
        Assert.Equal("partial-update", updated.UpdatedBy);
    }
}
