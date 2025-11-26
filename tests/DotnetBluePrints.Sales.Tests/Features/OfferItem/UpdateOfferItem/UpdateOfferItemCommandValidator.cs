using DotnetBlueprints.Sales.Application.Features.OfferItem.Update;
using FluentValidation;
using FluentValidation.TestHelper;

namespace DotnetBlueprints.Sales.Tests.Features.OfferItem.UpdateOfferItem;

public class UpdateOfferItemCommandValidatorTests
{
    private readonly UpdateOfferItemCommandValidator _validator;

    public UpdateOfferItemCommandValidatorTests()
    {
        _validator = new UpdateOfferItemCommandValidator();
    }

    private static UpdateOfferItemCommand CreateValidCommand()
    {
        return new UpdateOfferItemCommand
        {
            OfferItemId = Guid.NewGuid(),
            Name = "Valid Name",
            Quantity = 5,
            UnitPrice = 100m,
            UpdatedBy = "tester"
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
              .WithErrorMessage("OfferItemId is required.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_OfferItemId_Is_Valid()
    {
        var cmd = CreateValidCommand();

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.OfferItemId);
    }

    [Fact]
    public void Should_Not_Have_Error_When_Name_Is_Null_Or_Empty()
    {
        // null
        var cmdNull = CreateValidCommand();
        cmdNull.Name = null;

        var resultNull = _validator.TestValidate(cmdNull);
        resultNull.ShouldNotHaveValidationErrorFor(x => x.Name);

        // empty
        var cmdEmpty = CreateValidCommand();
        cmdEmpty.Name = string.Empty;

        var resultEmpty = _validator.TestValidate(cmdEmpty);
        resultEmpty.ShouldNotHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Should_Have_Error_When_Name_Is_Longer_Than_200()
    {
        var cmd = CreateValidCommand();
        cmd.Name = new string('a', 201);

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Should_Not_Have_Error_When_Name_Is_Within_200()
    {
        var cmd = CreateValidCommand();
        cmd.Name = new string('a', 200);

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Should_Have_Error_When_Quantity_Is_Zero_Or_Negative()
    {
        var cmdZero = CreateValidCommand();
        cmdZero.Quantity = 0;

        var resultZero = _validator.TestValidate(cmdZero);
        resultZero.ShouldHaveValidationErrorFor(x => x.Quantity)
                  .WithErrorMessage("Quantity must be greater than zero.");

        var cmdNegative = CreateValidCommand();
        cmdNegative.Quantity = -3;

        var resultNegative = _validator.TestValidate(cmdNegative);
        resultNegative.ShouldHaveValidationErrorFor(x => x.Quantity)
                      .WithErrorMessage("Quantity must be greater than zero.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_Quantity_Is_Null()
    {
        var cmd = CreateValidCommand();
        cmd.Quantity = null;

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.Quantity);
    }

    [Fact]
    public void Should_Not_Have_Error_When_Quantity_Is_Positive()
    {
        var cmd = CreateValidCommand();
        cmd.Quantity = 10;

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.Quantity);
    }

    [Fact]
    public void Should_Have_Error_When_UnitPrice_Is_Negative()
    {
        var cmd = CreateValidCommand();
        cmd.UnitPrice = -1m;

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.UnitPrice);
    }

    [Fact]
    public void Should_Not_Have_Error_When_UnitPrice_Is_Null()
    {
        var cmd = CreateValidCommand();
        cmd.UnitPrice = null;

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.UnitPrice);
    }

    [Fact]
    public void Should_Not_Have_Error_When_UnitPrice_Is_Zero_Or_Positive()
    {
        var cmdZero = CreateValidCommand();
        cmdZero.UnitPrice = 0m;

        var resultZero = _validator.TestValidate(cmdZero);
        resultZero.ShouldNotHaveValidationErrorFor(x => x.UnitPrice);

        var cmdPositive = CreateValidCommand();
        cmdPositive.UnitPrice = 250m;

        var resultPositive = _validator.TestValidate(cmdPositive);
        resultPositive.ShouldNotHaveValidationErrorFor(x => x.UnitPrice);
    }
}
