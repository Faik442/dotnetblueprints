using DotnetBlueprints.Sales.Application.Features.OfferItem.Delete;
using FluentValidation;
using FluentValidation.TestHelper;

namespace DotnetBlueprints.Sales.Tests.Features.OfferItem.DeleteOfferItem;

public class DeleteOfferItemCommandValidatorTests
{
    private readonly DeleteOfferItemCommandValidator _validator;

    public DeleteOfferItemCommandValidatorTests()
    {
        _validator = new DeleteOfferItemCommandValidator();
    }

    private static DeleteOfferItemCommand CreateValidCommand()
    {
        return new DeleteOfferItemCommand
        {
            OfferItemId = Guid.NewGuid(),
            DeletedBy = "tester"
        };
    }

    [Fact]
    public void Should_Have_Error_When_OfferItemId_Is_Empty()
    {
        // Arrange
        var cmd = CreateValidCommand();
        cmd.OfferItemId = Guid.Empty;

        // Act
        var result = _validator.TestValidate(cmd);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.OfferItemId)
              .WithErrorMessage("Offer item id is required.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_OfferItemId_Is_Valid()
    {
        var cmd = CreateValidCommand();

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.OfferItemId);
    }

    [Fact]
    public void Should_Have_Error_When_DeletedBy_Is_Empty()
    {
        var cmd = CreateValidCommand();
        cmd.DeletedBy = string.Empty;

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.DeletedBy)
              .WithErrorMessage("DeletedBy is required.");
    }

    [Fact]
    public void Should_Have_Error_When_DeletedBy_Is_Too_Long()
    {
        var cmd = CreateValidCommand();
        cmd.DeletedBy = new string('a', 101);

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.DeletedBy)
              .WithErrorMessage("DeletedBy cannot be longer than 100 characters.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_DeletedBy_Is_Valid()
    {
        var cmd = CreateValidCommand();
        cmd.DeletedBy = "some-user";

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.DeletedBy);
    }
}