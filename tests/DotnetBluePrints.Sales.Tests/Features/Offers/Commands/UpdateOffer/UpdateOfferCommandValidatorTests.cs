using DotnetBlueprints.Sales.Application.Features.Offers.Commands.Update;
using DotnetBlueprints.Sales.Domain.Enums;
using FluentValidation;
using FluentValidation.TestHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotnetBlueprints.Sales.Tests.Features.Offers.Commands.UpdateOffer;

public class UpdateOfferCommandValidatorTests
{
    private readonly UpdateOfferCommandValidator _validator;

    public UpdateOfferCommandValidatorTests()
    {
        _validator = new UpdateOfferCommandValidator();
    }

    private static UpdateOfferCommand CreateValidCommand()
    {
        return new UpdateOfferCommand
        {
            OfferId = Guid.NewGuid(),
            Title = "Geçerli Başlık",
            ValidUntil = DateTime.UtcNow.AddDays(3),
            Status = (int)OfferStatus.Accepted,
            UpdatedBy = "tester-user"
        };
    }

    [Fact]
    public void Should_Have_Error_When_OfferId_Is_Empty()
    {
        var cmd = CreateValidCommand();
        cmd.OfferId = Guid.Empty;

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.OfferId);
    }

    [Fact]
    public void Should_Not_Have_Error_When_OfferId_Is_Valid()
    {
        var cmd = CreateValidCommand();

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.OfferId);
    }

    [Fact]
    public void Should_Not_Have_Error_When_Title_Is_Null()
    {
        var cmd = CreateValidCommand();
        cmd.Title = null; // When(x => x.Title != null) => kurallar çalışmamalı

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void Should_Have_Error_When_Title_Is_Empty()
    {
        var cmd = CreateValidCommand();
        cmd.Title = string.Empty; // null değil, boş => When bloğu tetiklenir

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void Should_Have_Error_When_Title_Is_Longer_Than_100()
    {
        var cmd = CreateValidCommand();
        cmd.Title = new string('a', 101);

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void Should_Not_Have_Error_When_Title_Is_Within_100()
    {
        var cmd = CreateValidCommand();
        cmd.Title = new string('a', 100);

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void Should_Not_Have_Error_When_ValidUntil_Is_Null()
    {
        var cmd = CreateValidCommand();
        cmd.ValidUntil = null;

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.ValidUntil);
    }

    [Fact]
    public void Should_Have_Error_When_ValidUntil_Is_Past()
    {
        var cmd = CreateValidCommand();
        cmd.ValidUntil = DateTime.UtcNow.AddMinutes(-5);

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.ValidUntil);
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
    public void Should_Not_Have_Error_When_Status_Is_Null()
    {
        var cmd = CreateValidCommand();
        cmd.Status = null;

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.Status);
    }

    [Fact]
    public void Should_Have_Error_When_Status_Is_Invalid_Enum_Value()
    {
        var cmd = CreateValidCommand();
        cmd.Status = 9999; // OfferStatus’ta olmayan bir değer

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Status);
    }

    [Fact]
    public void Should_Not_Have_Error_When_Status_Is_Valid_Enum_Value()
    {
        var cmd = CreateValidCommand();
        cmd.Status = (int)OfferStatus.Accepted;

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.Status);
    }

    [Fact]
    public void Should_Have_Error_When_UpdatedBy_Is_Empty()
    {
        var cmd = CreateValidCommand();
        cmd.UpdatedBy = string.Empty;

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.UpdatedBy);
    }

    [Fact]
    public void Should_Have_Error_When_UpdatedBy_Is_Too_Long()
    {
        var cmd = CreateValidCommand();
        cmd.UpdatedBy = new string('x', 101);

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.UpdatedBy);
    }

    [Fact]
    public void Should_Not_Have_Any_Errors_When_Command_Is_Valid()
    {
        var cmd = CreateValidCommand();

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveAnyValidationErrors();
    }
}