using DotnetBlueprints.Sales.Application.DTOs;
using DotnetBlueprints.Sales.Application.Features.Offers.Queries.GetById;
using DotnetBlueprints.Sales.Application.Interfaces;
using DotnetBlueprints.Sales.Domain.Entities;
using DotnetBlueprints.Sales.Infrastructure.Persistence;
using DotnetBlueprints.SharedKernel.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotnetBlueprints.Sales.Tests.Features.Offers.Queries.GetById;

public class GetOfferByIdQueryHandlerTests
{
    private readonly SalesDbContext _context;
    private readonly GetOfferByIdQueryHandler _handler;

    public GetOfferByIdQueryHandlerTests()
    {
        var options = new DbContextOptionsBuilder<SalesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new SalesDbContext(options);
        _handler = new GetOfferByIdQueryHandler(_context);
    }

    [Fact]
    public async Task Handle_Should_Throw_NotFound_When_Offer_Not_Exists()
    {
        // Arrange
        var query = new GetOfferByIdQuery(Guid.NewGuid());

        // Act
        var act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task Handle_Should_Throw_NotFound_When_Offer_Is_Deleted()
    {
        // Arrange
        var offer = new Offer(
            userId: Guid.NewGuid(),
            companyId: Guid.NewGuid(),
            title: "Deleted Offer",
            validUntil: DateTime.UtcNow.AddDays(7),
            createdBy: "creator"
        );

        offer.Delete("seed-delete");

        _context.Offers.Add(offer);
        await _context.SaveChangesAsync();

        var query = new GetOfferByIdQuery(offer.Id);

        // Act
        var act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task Handle_Should_Return_OfferDto_With_Active_Items_Only()
    {
        // Arrange
        var offer = new Offer(
            userId: Guid.NewGuid(),
            companyId: Guid.NewGuid(),
            title: "My Offer",
            validUntil: new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            createdBy: "creator"
        );

        _context.Offers.Add(offer);
        await _context.SaveChangesAsync();

        // 1 aktif, 1 silinmiş item
        var activeItem = new DotnetBlueprints.Sales.Domain.Entities.OfferItem(
            name: "Item 1",
            quantity: 2,
            unitPrice: 100m,
            offerId: offer.Id
        );

        var deletedItem = new DotnetBlueprints.Sales.Domain.Entities.OfferItem(
            name: "Item 2",
            quantity: 1,
            unitPrice: 50m,
            offerId: offer.Id
        );
        deletedItem.Delete("seed-delete");

        _context.OfferItems.AddRange(activeItem, deletedItem);
        await _context.SaveChangesAsync();

        var query = new GetOfferByIdQuery(offer.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert - temel offer alanları
        Assert.Equal(offer.Id, result.Id);
        Assert.Equal(offer.Title, result.Title);
        Assert.Equal(offer.ValidUntil, result.ValidUntil);
        Assert.Equal(offer.Status.ToString(), result.Status);

        // Sadece silinmemiş item gelmeli
        Assert.Single(result.Items);

        var dtoItem = result.Items.Single();
        Assert.Equal(activeItem.Id, dtoItem.Id);
        Assert.Equal(activeItem.Name, dtoItem.Name);
        Assert.Equal(activeItem.Quantity, dtoItem.Quantity);
        Assert.Equal(activeItem.UnitPrice, dtoItem.UnitPrice);

        // TotalPrice domain'de nasıl hesaplanıyorsa, dto da onunla aynı olmalı
        Assert.Equal(offer.TotalPrice, result.TotalPrice);
    }
}