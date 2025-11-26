using DotnetBlueprints.Sales.Application.Features.Offers.Commands.UpdateStatus;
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

namespace DotnetBlueprints.Sales.Tests.Features.Offers.Commands.UpdateOfferStatus;

public class UpdateOfferStatusCommandHandlerTests
{
    private readonly SalesDbContext _realContext;
    private readonly Mock<ISalesDbContext> _dbMock;
    private readonly Mock<IAuditHistoryRepository> _auditRepoMock;
    private readonly Mock<IDbContextTransaction> _txMock;
    private readonly UpdateOfferStatusCommandHandler _handler;

    public UpdateOfferStatusCommandHandlerTests()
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

        _handler = new UpdateOfferStatusCommandHandler(_dbMock.Object, _auditRepoMock.Object);
    }

    [Fact]
    public async Task Handle_Should_Throw_NotFound_When_Offer_Not_Found()
    {
        // Arrange
        var cmd = new UpdateOfferStatusCommand(
            OfferId: Guid.NewGuid(),
            NewStatus: OfferStatus.Accepted,
            ChangedBy: "tester"
        );

        // Act
        var act = async () => await _handler.Handle(cmd, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task Handle_Should_Throw_ValueAlreadySet_When_Status_Is_Same()
    {
        // Arrange: status neyse onu koruyup aynı değerle command gönderiyoruz
        var offer = new Offer(
            userId: Guid.NewGuid(),
            companyId: Guid.NewGuid(),
            title: "My Offer",
            validUntil: DateTime.UtcNow.AddDays(5),
            createdBy: "creator"
        );

        // Domain default status neyse, onu kullanacağız
        var currentStatus = offer.Status;

        _realContext.Offers.Add(offer);
        await _realContext.SaveChangesAsync();

        var cmd = new UpdateOfferStatusCommand(
            OfferId: offer.Id,
            NewStatus: currentStatus,
            ChangedBy: "tester"
        );

        // Act
        var act = async () => await _handler.Handle(cmd, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ValueAlreadySetException>(act);
    }

    [Fact]
    public async Task Handle_Should_Update_Status_Add_Audit_And_Outbox_And_Commit()
    {
        // Arrange
        var offer = new Offer(
            userId: Guid.NewGuid(),
            companyId: Guid.NewGuid(),
            title: "Old Status Offer",
            validUntil: DateTime.UtcNow.AddDays(10),
            createdBy: "creator"
        );

        var originalStatus = offer.Status;

        _realContext.Offers.Add(offer);
        await _realContext.SaveChangesAsync();

        // Orijinal statüye göre farklı bir status seçelim
        var newStatus = originalStatus == OfferStatus.Accepted
            ? OfferStatus.Rejected
            : OfferStatus.Accepted;

        var cmd = new UpdateOfferStatusCommand(
            OfferId: offer.Id,
            NewStatus: newStatus,
            ChangedBy: "status-changer"
        );

        // Act
        var result = await _handler.Handle(cmd, CancellationToken.None);

        // Assert - Unit dönmeli
        Assert.Equal(Unit.Value, result);

        // Offer gerçekten güncellenmiş mi?
        var updated = await _realContext.Offers.FirstAsync(o => o.Id == offer.Id);
        Assert.Equal(newStatus, updated.Status);

        // Outbox kaydı oluşmuş mu?
        var outboxCount = await _realContext.OutboxMessages.CountAsync();
        Assert.Equal(1, outboxCount);

        // Transaction & SaveChanges çağrıldı mı?
        _dbMock.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _dbMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _txMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);

        // Audit log en az bir kez yazılmış olmalı
        _auditRepoMock.Verify(x => x.Add(It.IsAny<AuditHistory>()), Times.AtLeastOnce());
    }
}