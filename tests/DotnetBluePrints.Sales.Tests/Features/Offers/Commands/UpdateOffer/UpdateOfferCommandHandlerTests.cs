using DotnetBlueprints.Sales.Application.Features.Offers.Commands.Update;
using DotnetBlueprints.Sales.Application.Interfaces;
using DotnetBlueprints.Sales.Domain.Entities;
using DotnetBlueprints.Sales.Domain.Enums;
using DotnetBlueprints.Sales.Infrastructure.Persistence;
using DotnetBlueprints.SharedKernel.Audit;
using DotnetBlueprints.SharedKernel.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;
using Moq;
using System.Text.Json;

namespace DotnetBlueprints.Sales.Tests.Features.Offers.Commands.UpdateOffer;

public class UpdateOfferCommandHandlerTests
{
    private readonly SalesDbContext _realContext;
    private readonly Mock<ISalesDbContext> _dbMock;
    private readonly Mock<IAuditHistoryRepository> _auditRepoMock;
    private readonly Mock<IDbContextTransaction> _txMock;
    private readonly UpdateOfferCommandHandler _handler;

    public UpdateOfferCommandHandlerTests()
    {
        var options = new DbContextOptionsBuilder<SalesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _realContext = new SalesDbContext(options);

        _dbMock = new Mock<ISalesDbContext>();
        _auditRepoMock = new Mock<IAuditHistoryRepository>();
        _txMock = new Mock<IDbContextTransaction>();

        // DbSet'leri gerçek context'e delege et
        _dbMock.SetupGet(x => x.Offers)
               .Returns(_realContext.Offers);

        _dbMock.SetupGet(x => x.OutboxMessages)
               .Returns(_realContext.OutboxMessages);

        // Transaction
        _dbMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
               .ReturnsAsync(_txMock.Object);

        // SaveChanges -> gerçek context
        _dbMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
               .Returns((CancellationToken ct) => _realContext.SaveChangesAsync(ct));

        _handler = new UpdateOfferCommandHandler(_dbMock.Object, _auditRepoMock.Object);
    }

    [Fact]
    public async Task Handle_Should_Throw_NotFound_When_Offer_Not_Found()
    {
        // Arrange
        var cmd = new UpdateOfferCommand
        {
            OfferId = Guid.NewGuid(),
            Title = "New Title",
            ValidUntil = DateTime.UtcNow.AddDays(5),
            Status = (int)OfferStatus.Accepted,
            UpdatedBy = "tester"
        };

        // Act
        var act = async () => await _handler.Handle(cmd, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task Handle_Should_Throw_NotFound_When_Offer_Already_Deleted()
    {
        // Arrange
        var offer = new Offer(
            userId: Guid.NewGuid(),
            companyId: Guid.NewGuid(),
            title: "Deleted Offer",
            validUntil: DateTime.UtcNow.AddDays(7),
            createdBy: "creator"
        );

        offer.Delete("seed-deleted");

        _realContext.Offers.Add(offer);
        await _realContext.SaveChangesAsync();

        var cmd = new UpdateOfferCommand
        {
            OfferId = offer.Id,
            Title = "Try Update",
            ValidUntil = DateTime.UtcNow.AddDays(10),
            Status = (int)OfferStatus.Rejected,
            UpdatedBy = "tester"
        };

        // Act
        var act = async () => await _handler.Handle(cmd, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task Handle_Should_Update_Fields_Add_Audit_And_Outbox_And_Commit()
    {
        // Arrange
        var offer = new Offer(
            userId: Guid.NewGuid(),
            companyId: Guid.NewGuid(),
            title: "Old Title",
            validUntil: DateTime.UtcNow.AddDays(3),
            createdBy: "creator"
        );

        _realContext.Offers.Add(offer);
        await _realContext.SaveChangesAsync();

        var newTitle = "Updated Title";
        var newValidUntil = DateTime.UtcNow.AddDays(15);
        var newStatus = OfferStatus.Accepted;
        var updatedBy = "updater-user";

        var cmd = new UpdateOfferCommand
        {
            OfferId = offer.Id,
            Title = newTitle,
            ValidUntil = newValidUntil,
            Status = (int)newStatus,
            UpdatedBy = updatedBy
        };

        // Act
        var result = await _handler.Handle(cmd, CancellationToken.None);

        // Assert - Unit dönmeli
        Assert.Equal(Unit.Value, result);

        // Offer gerçekten güncellenmiş mi?
        var updated = await _realContext.Offers.FirstAsync(o => o.Id == offer.Id);

        Assert.Equal(newTitle, updated.Title);
        Assert.Equal(newValidUntil, updated.ValidUntil);
        Assert.Equal(newStatus, updated.Status);
        Assert.Equal(updatedBy, updated.UpdatedBy);
        Assert.NotEqual(default, updated.UpdatedDate);

        // Outbox kaydı oluşmuş mu?
        var outboxCount = await _realContext.OutboxMessages.CountAsync();
        Assert.Equal(1, outboxCount);

        // Transaction & SaveChanges çağrıldı mı?
        _dbMock.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _dbMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _txMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);

        // Audit log'lar eklendi mi? (AuditHistory tipini kendi shared kernel'ine göre düzelt)
        _auditRepoMock.Verify(x => x.Add(It.IsAny<AuditHistory>()), Times.AtLeastOnce());
    }
}