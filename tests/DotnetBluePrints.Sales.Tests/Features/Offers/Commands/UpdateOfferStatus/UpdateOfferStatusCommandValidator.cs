using DotnetBlueprints.Sales.Application.Features.Offers.Commands.UpdateStatus;
using DotnetBlueprints.Sales.Domain.Enums;
using DotnetBlueprints.SharedKernel.Exceptions;
using FluentValidation;
using FluentValidation.TestHelper;

namespace DotnetBlueprints.Sales.Tests.Features.Offers.Commands.UpdateOfferStatus;

public class UpdateOfferStatusCommandValidatorTests
{
    private readonly UpdateOfferStatusCommandValidator _validator;

    public UpdateOfferStatusCommandValidatorTests()
    {
        _validator = new UpdateOfferStatusCommandValidator();
    }

    private static UpdateOfferStatusCommand CreateValidCommand()
    {
        return new UpdateOfferStatusCommand(
            OfferId: Guid.NewGuid(),
            NewStatus: OfferStatus.Accepted,
            ChangedBy: "tester-user"
        );
    }

    [Fact]
    public void Should_Have_Error_When_OfferId_Is_Empty()
    {
        // Arrange
        var cmd = new UpdateOfferStatusCommand(
            OfferId: Guid.Empty,
            NewStatus: OfferStatus.Accepted,
            ChangedBy: "tester-user"
        );

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.OfferId)
              .WithErrorMessage(ExceptionMessages.FieldRequired("OfferId"));
    }

    [Fact]
    public void Should_Not_Have_Error_When_OfferId_Is_Valid()
    {
        var cmd = CreateValidCommand();

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.OfferId);
    }

    [Fact]
    public void Should_Have_Error_When_NewStatus_Is_Invalid_Enum_Value()
    {
        // Enum’a cast edilen ama tanımlı olmayan bir değer
        var cmd = new UpdateOfferStatusCommand(
            OfferId: Guid.NewGuid(),
            NewStatus: (OfferStatus)9999,
            ChangedBy: "tester-user"
        );

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.NewStatus)
              .WithErrorMessage(ExceptionMessages.InvalidEnumValue(nameof(UpdateOfferStatusCommand.NewStatus)));
    }

    [Fact]
    public void Should_Not_Have_Error_When_NewStatus_Is_Valid_Enum_Value()
    {
        var cmd = CreateValidCommand(); // Accepted vb.

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.NewStatus);
    }

    [Fact]
    public void Should_Have_Error_When_ChangedBy_Is_Empty()
    {
        var cmd = new UpdateOfferStatusCommand(
            OfferId: Guid.NewGuid(),
            NewStatus: OfferStatus.Accepted,
            ChangedBy: string.Empty
        );

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.ChangedBy)
              .WithErrorMessage(ExceptionMessages.FieldRequired("ChangedBy"));
    }

    [Fact]
    public void Should_Not_Have_Error_When_ChangedBy_Is_Valid()
    {
        var cmd = CreateValidCommand();

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.ChangedBy);
    }

    [Fact]
    public void Should_Not_Have_Any_Errors_When_Command_Is_Valid()
    {
        var cmd = CreateValidCommand();

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveAnyValidationErrors();
    }
}