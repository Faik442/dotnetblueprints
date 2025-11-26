using DotnetBlueprints.Sales.Application.Features.Offers.Commands.Create;
using FluentValidation;
using FluentValidation.TestHelper;
using MediatR;

namespace DotnetBlueprints.Sales.Tests.Features.Offers.Commands.CreateOffer;
public class CreateOfferCommandValidatorTests
{
    private readonly CreateOfferCommandValidator _validator;

    public CreateOfferCommandValidatorTests()
    {
        _validator = new CreateOfferCommandValidator();
    }

    private static CreateOfferCommand CreateValidCommand()
    {
        return new CreateOfferCommand
        {
            UserId = Guid.NewGuid(),
            CompanyId = Guid.NewGuid(),
            Title = "Geçerli Başlık",
            ValidUntil = DateTime.UtcNow.AddDays(1),
            CreatedBy = "tester"
        };
    }

    [Fact]
    public void Should_Have_Error_When_Title_Is_Empty()
    {
        var cmd = CreateValidCommand();
        cmd.Title = string.Empty;

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Title)
              .WithErrorMessage("Title is required.");
    }

    [Fact]
    public void Should_Have_Error_When_Title_Is_Too_Long()
    {
        var cmd = CreateValidCommand();
        cmd.Title = new string('a', 101);

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Title)
              .WithErrorMessage("Title must be at most 100 characters.");
    }

    [Fact]
    public void Should_Have_Error_When_ValidUntil_Is_Past_Or_Now()
    {
        var cmd = CreateValidCommand();
        cmd.ValidUntil = DateTime.UtcNow.AddMinutes(-1);

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.ValidUntil)
              .WithErrorMessage("ValidUntil must be a future date.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_ValidUntil_Is_Future()
    {
        var cmd = CreateValidCommand();
        cmd.ValidUntil = DateTime.UtcNow.AddMinutes(5);

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.ValidUntil);
    }

    [Fact]
    public void Should_Not_Have_Error_When_Command_Is_Valid()
    {
        var cmd = CreateValidCommand();

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveAnyValidationErrors();
    }
}