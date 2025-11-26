using DotnetBlueprints.Elastic.Services;
using DotnetBlueprints.Sales.Domain.Entities;
using DotnetBlueprints.Sales.Domain.Enums;
using MediatR;
using Moq;
using Nest;

namespace DotnetBlueprints.Sales.Application.Features.Offers.Queries.SearchOffer;

public class SearchOffersQueryHandlerTests
{
    private readonly Mock<IElasticService> _elasticMock;
    private readonly SearchOffersQueryHandler _handler;

    public SearchOffersQueryHandlerTests()
    {
        _elasticMock = new Mock<IElasticService>();

        // Default response: boş document listesi
        var emptyResponse = new Mock<ISearchResponse<Offer>>();
        emptyResponse.SetupGet(r => r.Documents)
                     .Returns(Array.Empty<Offer>());

        // Buradaki delegate tipi senin IElasticService imzana göre
        // Func<SearchDescriptor<Offer>, ISearchRequest> veya
        // Func<SearchDescriptor<Offer>, SearchDescriptor<Offer>> olabilir.
        _elasticMock
            .Setup(s => s.SearchAsync<Offer>(It.IsAny<Func<SearchDescriptor<Offer>, ISearchRequest>>()))
            .ReturnsAsync(emptyResponse.Object);

        _handler = new SearchOffersQueryHandler(_elasticMock.Object);
    }

    [Fact]
    public async Task Handle_Should_Call_ElasticService_With_Query()
    {
        // Arrange
        var query = new SearchOffersQuery
        {
            Keyword = "teklif",
            CompanyId = Guid.NewGuid(),
            MinTotalPrice = 10,
            MaxTotalPrice = 100,
            Status = OfferStatus.Accepted,
            ValidFrom = DateTime.UtcNow.AddDays(-1),
            ValidTo = DateTime.UtcNow.AddDays(1)
        };

        // Act
        await _handler.Handle(query, CancellationToken.None);

        // Assert
        _elasticMock.Verify(
            x => x.SearchAsync<Offer>(It.IsAny<Func<SearchDescriptor<Offer>, ISearchRequest>>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_Should_Return_Documents_Sorted_By_CreatedDate_Descending()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var older = CreateOffer(now.AddDays(-1));
        var newer = CreateOffer(now);

        var responseMock = new Mock<ISearchResponse<Offer>>();
        responseMock.SetupGet(r => r.Documents)
                    .Returns(new[] { older, newer }); // bilerek karışık veriyoruz

        _elasticMock
            .Setup(s => s.SearchAsync<Offer>(It.IsAny<Func<SearchDescriptor<Offer>, ISearchRequest>>()))
            .ReturnsAsync(responseMock.Object);

        var query = new SearchOffersQuery();

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.Equal(2, result.Count);
        // ilk eleman en yeni olmalı
        Assert.Equal(newer.CreatedDate, result[0].CreatedDate);
        Assert.Equal(older.CreatedDate, result[1].CreatedDate);
    }

    private static Offer CreateOffer(DateTime createdDate)
    {
        // Domain ctor’unu senin pattern’e göre kullandım
        var offer = new Offer(
            userId: Guid.NewGuid(),
            companyId: Guid.NewGuid(),
            title: "Sample Offer",
            validUntil: DateTime.UtcNow.AddDays(10),
            createdBy: "unit-test");

        // CreatedDate setter private ise reflection ile basıyoruz
        var createdProp = typeof(Offer).GetProperty("CreatedDate");
        createdProp?.SetValue(offer, createdDate);

        return offer;
    }
}