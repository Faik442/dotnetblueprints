using DotnetBlueprints.Sales.Application.Features.Offers.Commands.Delete;
using FluentValidation;
using FluentValidation.TestHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotnetBlueprints.Sales.Tests.Features.Offers.Commands.DeleteOffer;

public class DeleteOfferCommandValidatorTests
{
    private readonly DeleteOfferCommandValidator _validator;

    public DeleteOfferCommandValidatorTests()
    {
        _validator = new DeleteOfferCommandValidator();
    }

    private static DeleteOfferCommand CreateValidCommand()
    {
        return new DeleteOfferCommand
        {
            OfferId = Guid.NewGuid(),
            DeletedBy = "tester-user"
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
    public void Should_Not_Have_Error_When_OfferId_Is_Valid()
    {
        var cmd = CreateValidCommand();

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.OfferId);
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
    public void Should_Not_Have_Error_When_DeletedBy_Is_Valid()
    {
        var cmd = CreateValidCommand();
        cmd.DeletedBy = "some-user";

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.DeletedBy);
    }

    [Fact]
    public void Should_Not_Have_Any_Errors_When_Command_Is_Valid()
    {
        var cmd = CreateValidCommand();

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
