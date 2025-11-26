using DotnetBlueprints.Sales.Application.Features.Offers.Queries.GetById;
using FluentValidation;
using FluentValidation.TestHelper;

namespace DotnetBlueprints.Sales.Tests.Features.Offers.Queries.GetById;

public class GetOfferByIdQueryValidatorTests
{
    private readonly GetOfferByIdQueryValidator _validator;

    public GetOfferByIdQueryValidatorTests()
    {
        _validator = new GetOfferByIdQueryValidator();
    }

    private static GetOfferByIdQuery CreateValidQuery()
    {
        return new GetOfferByIdQuery(Guid.NewGuid());
    }

    [Fact]
    public void Should_Have_Error_When_OfferId_Is_Empty()
    {
        // Arrange
        var query = new GetOfferByIdQuery(Guid.Empty);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.OfferId)
              .WithErrorMessage("OfferId must not be empty.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_OfferId_Is_Valid()
    {
        // Arrange
        var query = CreateValidQuery();

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.OfferId);
    }

    [Fact]
    public void Should_Not_Have_Any_Errors_For_Valid_Query()
    {
        // Arrange
        var query = CreateValidQuery();

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }
}
