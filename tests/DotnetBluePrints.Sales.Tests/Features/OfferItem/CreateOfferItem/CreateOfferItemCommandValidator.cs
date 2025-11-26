using DotnetBlueprints.Sales.Application.Features.OfferItem.Create;
using FluentValidation;
using FluentValidation.TestHelper;

namespace DotnetBlueprints.Sales.Tests.Features.OfferItem.CreateOfferItem;

public sealed class CreateOfferItemCommandValidatorTests
{
    private readonly CreateOfferItemCommandValidator _validator;

    public CreateOfferItemCommandValidatorTests()
    {
        _validator = new CreateOfferItemCommandValidator();
    }

    private static CreateOfferItemCommand CreateValidCommand()
    {
        return new CreateOfferItemCommand
        {
            OfferId = Guid.NewGuid(),
            Name = "Kasko Sigortası",
            Quantity = 1,
            UnitPrice = 1000m
        };
    }

    [Fact]
    public void Should_Have_Error_When_OfferId_Is_Empty()
    {
        var cmd = CreateValidCommand();
        cmd.OfferId = Guid.Empty;

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.OfferId)
              .WithErrorMessage("OfferId is required.");
    }

    [Fact]
    public void Should_Have_Error_When_Name_Is_Empty()
    {
        var cmd = CreateValidCommand();
        cmd.Name = string.Empty;

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Name)
              .WithErrorMessage("Name is required.");
    }

    [Fact]
    public void Should_Have_Error_When_Name_Is_Too_Long()
    {
        var cmd = CreateValidCommand();
        cmd.Name = new string('a', 251);

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Should_Have_Error_When_Quantity_Is_Zero()
    {
        var cmd = CreateValidCommand();
        cmd.Quantity = 0;

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Quantity)
              .WithErrorMessage("Quantity must be greater than zero.");
    }

    [Fact]
    public void Should_Have_Error_When_Quantity_Is_Negative()
    {
        var cmd = CreateValidCommand();
        cmd.Quantity = -5;

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Quantity)
              .WithErrorMessage("Quantity must be greater than zero.");
    }

    [Fact]
    public void Should_Have_Error_When_UnitPrice_Is_Negative()
    {
        var cmd = CreateValidCommand();
        cmd.UnitPrice = -1m;

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.UnitPrice)
              .WithErrorMessage("UnitPrice must be zero or greater.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_Command_Is_Valid()
    {
        var cmd = CreateValidCommand();

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
