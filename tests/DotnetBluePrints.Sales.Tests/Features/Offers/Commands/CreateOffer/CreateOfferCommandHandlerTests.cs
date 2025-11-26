using DotnetBlueprints.Sales.Application.Features.Offers.Commands.Create;
using DotnetBlueprints.Sales.Application.Interfaces;
using DotnetBlueprints.Sales.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;
using Moq;
using System.Text.Json;

namespace DotnetBlueprints.Sales.Tests.Features.Offers.Commands.CreateOffer;

public class CreateOfferCommandHandlerTests
{
    private readonly Mock<ISalesDbContext> _dbMock;
    private readonly Mock<DbSet<Offer>> _offersSetMock;
    private readonly Mock<DbSet<OutboxMessage>> _outboxSetMock;
    private readonly Mock<IDbContextTransaction> _txMock;
    private readonly CreateOfferCommandHandler _handler;

    public CreateOfferCommandHandlerTests()
    {
        _dbMock = new Mock<ISalesDbContext>();

        _offersSetMock = new Mock<DbSet<Offer>>();
        _outboxSetMock = new Mock<DbSet<OutboxMessage>>();
        _txMock = new Mock<IDbContextTransaction>();

        _dbMock.SetupGet(x => x.Offers)
               .Returns(_offersSetMock.Object);

        _dbMock.SetupGet(x => x.OutboxMessages)
               .Returns(_outboxSetMock.Object);

        _dbMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
               .ReturnsAsync(_txMock.Object);

        _dbMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
               .ReturnsAsync(1);

        _handler = new CreateOfferCommandHandler(_dbMock.Object);
    }

    [Fact]
    public async Task Handle_Should_Create_Offer_And_Outbox_And_Commit_Transaction()
    {
        // Arrange
        var cmd = new CreateOfferCommand
        {
            UserId = Guid.NewGuid(),
            CompanyId = Guid.NewGuid(),
            Title = "Kasko Teklifi",
            ValidUntil = DateTime.UtcNow.Date.AddDays(7),
            CreatedBy = "tester-user"
        };

        Offer? capturedOffer = null;
        _offersSetMock
            .Setup(s => s.Add(It.IsAny<Offer>()))
            .Callback<Offer>(o => capturedOffer = o);

        OutboxMessage? capturedOutbox = null;
        _outboxSetMock
            .Setup(s => s.Add(It.IsAny<OutboxMessage>()))
            .Callback<OutboxMessage>(o => capturedOutbox = o);

        // Act
        var resultId = await _handler.Handle(cmd, CancellationToken.None);

        // Assert - Offer doğru oluşturulmuş mu?
        Assert.NotNull(capturedOffer);
        Assert.Equal(cmd.UserId, capturedOffer!.UserId);
        Assert.Equal(cmd.CompanyId, capturedOffer.CompanyId);
        Assert.Equal(cmd.Title, capturedOffer.Title);
        Assert.Equal(cmd.ValidUntil, capturedOffer.ValidUntil);
        // CreatedBy gibi alanlar ctor içinde set ediliyorsa istersen bunları da assert edebilirsin

        // Dönen Id, eklenen offer’ın Id’siyle aynı mı?
        Assert.Equal(capturedOffer.Id, resultId);
        Assert.NotEqual(Guid.Empty, resultId);

        // Outbox eklenmiş mi?
        Assert.NotNull(capturedOutbox);
        _outboxSetMock.Verify(s => s.Add(It.IsAny<OutboxMessage>()), Times.Once);

        // Transaction ve SaveChanges çağrılmış mı?
        _dbMock.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _dbMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _txMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}