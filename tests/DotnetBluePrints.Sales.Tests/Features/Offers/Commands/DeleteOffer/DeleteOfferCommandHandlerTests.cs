using DotnetBlueprints.Sales.Application.Features.Offers.Commands.Delete;
using DotnetBlueprints.Sales.Application.Interfaces;
using DotnetBlueprints.Sales.Domain.Entities;
using DotnetBlueprints.Sales.Infrastructure.Persistence;
using DotnetBlueprints.SharedKernel.Audit;
using DotnetBlueprints.SharedKernel.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace DotnetBlueprints.Sales.Tests.Features.Offers.Commands.DeleteOffer;

public class DeleteOfferCommandHandlerTests
{
    private readonly SalesDbContext _realContext;
    private readonly Mock<ISalesDbContext> _dbMock;
    private readonly Mock<IAuditHistoryRepository> _auditRepoMock;
    private readonly Mock<IDbContextTransaction> _txMock;
    private readonly DeleteOfferCommandHandler _handler;

    public DeleteOfferCommandHandlerTests()
    {
        var options = new DbContextOptionsBuilder<SalesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _realContext = new SalesDbContext(options);

        _dbMock = new Mock<ISalesDbContext>();
        _auditRepoMock = new Mock<IAuditHistoryRepository>();
        _txMock = new Mock<IDbContextTransaction>();

        // DbSet yönlendirmeleri gerçek context'e
        _dbMock.SetupGet(x => x.Offers)
               .Returns(_realContext.Offers);

        _dbMock.SetupGet(x => x.OutboxMessages)
               .Returns(_realContext.OutboxMessages);

        // Transaction mock
        _dbMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
               .ReturnsAsync(_txMock.Object);

        // SaveChanges -> gerçek context
        _dbMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
               .Returns((CancellationToken ct) => _realContext.SaveChangesAsync(ct));

        _handler = new DeleteOfferCommandHandler(_dbMock.Object, _auditRepoMock.Object);
    }

    [Fact]
    public async Task Handle_Should_Throw_NotFound_When_Offer_Not_Found()
    {
        // Arrange
        var cmd = new DeleteOfferCommand
        {
            OfferId = Guid.NewGuid(),
            DeletedBy = "tester"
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
            title: "Silinmiş Teklif",
            validUntil: DateTime.UtcNow.AddDays(5),
            createdBy: "creator"
        );

        // Domain metoduyla soft delete
        offer.Delete("seed-deleted");

        _realContext.Offers.Add(offer);
        await _realContext.SaveChangesAsync();

        var cmd = new DeleteOfferCommand
        {
            OfferId = offer.Id,
            DeletedBy = "tester"
        };

        // Act
        var act = async () => await _handler.Handle(cmd, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task Handle_Should_SoftDelete_Offer_Add_Audit_And_Outbox_And_Commit()
    {
        // Arrange
        var offer = new Offer(
            userId: Guid.NewGuid(),
            companyId: Guid.NewGuid(),
            title: "Aktif Teklif",
            validUntil: DateTime.UtcNow.AddDays(10),
            createdBy: "creator"
        );

        _realContext.Offers.Add(offer);
        await _realContext.SaveChangesAsync();

        var cmd = new DeleteOfferCommand
        {
            OfferId = offer.Id,
            DeletedBy = "deleter-user"
        };

        // Act
        var result = await _handler.Handle(cmd, CancellationToken.None);

        // Assert - Unit döndü mü
        Assert.Equal(Unit.Value, result);

        // Offer gerçekten soft delete olmuş mu?
        var updated = await _realContext.Offers.IgnoreQueryFilters().FirstAsync(o => o.Id == offer.Id);
        Assert.True(updated.IsDeleted);

        // Outbox kaydı oluşmuş mu?
        var outboxCount = await _realContext.OutboxMessages.CountAsync();
        Assert.Equal(1, outboxCount);

        // Transaction & SaveChanges çağrıları
        _dbMock.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _dbMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _txMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);

        // Audit log en az bir kere yazılmış olmalı
        _auditRepoMock.Verify(x => x.Add(It.IsAny<AuditHistory>()), Times.AtLeastOnce());
    }
}

