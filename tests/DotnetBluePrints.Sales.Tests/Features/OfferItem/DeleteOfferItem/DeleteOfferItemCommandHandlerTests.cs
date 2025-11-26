using DotnetBlueprints.Sales.Application.Features.OfferItem.Delete;
using DotnetBlueprints.Sales.Application.Interfaces;
using DotnetBlueprints.Sales.Infrastructure.Persistence;
using DotnetBlueprints.SharedKernel.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotnetBlueprints.Sales.Tests.Features.OfferItem.DeleteOfferItem;

public class DeleteOfferItemCommandHandlerTests
{
    private readonly SalesDbContext _context;
    private readonly DeleteOfferItemCommandHandler _handler;

    public DeleteOfferItemCommandHandlerTests()
    {
        var options = new DbContextOptionsBuilder<SalesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new SalesDbContext(options);
        _handler = new DeleteOfferItemCommandHandler(_context);
    }

    [Fact]
    public async Task Handle_Should_Throw_NotFound_When_OfferItem_Does_Not_Exist()
    {
        // Arrange
        var command = new DeleteOfferItemCommand
        {
            OfferItemId = Guid.NewGuid(),
            DeletedBy = "tester"
        };

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task Handle_Should_Throw_NotFound_When_OfferItem_Is_Already_Deleted()
    {
        // Arrange
        var offerItem = new DotnetBlueprints.Sales.Domain.Entities.OfferItem(
            name: "Test Item",
            quantity: 1,
            unitPrice: 100m,
            offerId: Guid.NewGuid()
        );

        // Domain method’ini kullanarak silinmiş gibi işaretleyelim
        offerItem.Delete("seed-user");

        _context.OfferItems.Add(offerItem);
        await _context.SaveChangesAsync();

        var command = new DeleteOfferItemCommand
        {
            OfferItemId = offerItem.Id,
            DeletedBy = "tester"
        };

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task Handle_Should_Mark_OfferItem_As_Deleted_And_Save()
    {
        // Arrange
        var offerItem = new DotnetBlueprints.Sales.Domain.Entities.OfferItem(
            name: "Test Item",
            quantity: 2,
            unitPrice: 150m,
            offerId: Guid.NewGuid()
        );

        _context.OfferItems.Add(offerItem);
        await _context.SaveChangesAsync();

        var command = new DeleteOfferItemCommand
        {
            OfferItemId = offerItem.Id,
            DeletedBy = "tester"
        };

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var updated = await _context.OfferItems.FindAsync(offerItem.Id);

        Assert.NotNull(updated);
        Assert.True(updated!.IsDeleted);
        // Eğer DeletedBy benzeri bir alan varsa onu da kontrol edebilirsin:
        // Assert.Equal("tester", updated.DeletedBy);
    }
}