using DotnetBlueprints.Auth.Application.Features.User.Commands.RemoveUserFromCompany;
using DotnetBlueprints.Auth.Application.Features.User.Commands.UpdateUserProfile;
using DotnetBlueprints.Auth.Application.Interfaces;
using DotnetBlueprints.Auth.Domain.Entities;
using DotnetBlueprints.Auth.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.RemoveUserFromCompany;

public class UpdateUserProfileCommandHandlerTests
{
    private readonly AuthDbContext _context;
    private readonly UpdateUserProfileCommandHandler _handler;

    public UpdateUserProfileCommandHandlerTests()
    {
        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new AuthDbContext(options);
        _handler = new UpdateUserProfileCommandHandler(_context);
    }

    [Fact]
    public async Task Handle_Should_Throw_InvalidOperation_When_Email_In_Use_By_Other_User()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var email = "user@example.com";

        var user = CreateUser(userId, email: "old@example.com", displayName: "Old User", isDeleted: false);
        var otherUser = CreateUser(otherUserId, email: email, displayName: "Other User", isDeleted: false);

        _context.Users.AddRange(user, otherUser);
        await _context.SaveChangesAsync();

        var command = new UpdateUserProfileCommand(
            UserId: userId,
            Email: email,            // başka user'da kullanılan mail
            DisplayName: "New Name"
        );

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(act);
    }

    [Fact]
    public async Task Handle_Should_Throw_KeyNotFound_When_User_Not_Found()
    {
        // Arrange
        var command = new UpdateUserProfileCommand(
            UserId: Guid.NewGuid(),
            Email: "new@example.com",
            DisplayName: "New Name"
        );

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(act);
    }

    [Fact]
    public async Task Handle_Should_Update_Email_And_DisplayName_When_Different()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var originalEmail = "old@example.com";
        var originalName = "Old Name";

        var user = CreateUser(userId, originalEmail, originalName, isDeleted: false);
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var newEmail = "new@example.com";
        var newName = "New Name";

        var command = new UpdateUserProfileCommand(
            UserId: userId,
            Email: newEmail,
            DisplayName: newName
        );

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var updated = await _context.Users.FirstAsync(u => u.Id == userId);

        Assert.Equal(newEmail, updated.Email);
        Assert.Equal(newName, updated.DisplayName);
    }

    [Fact]
    public async Task Handle_Should_Update_Only_DisplayName_When_Email_Is_Same_Ignoring_Case()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "user@example.com";
        var user = CreateUser(userId, email, "Old Name", isDeleted: false);

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var command = new UpdateUserProfileCommand(
            UserId: userId,
            Email: "USER@EXAMPLE.COM", // case farkı
            DisplayName: "New Name"
        );

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var updated = await _context.Users.FirstAsync(u => u.Id == userId);

        // Email case-insensitive aynı kaldı (domain method ne yapıyorsa ona göre)
        Assert.Equal(email, updated.Email);
        Assert.Equal("New Name", updated.DisplayName);
    }

    // --- Helper ---

    private static User CreateUser(Guid id, string email, string displayName, bool isDeleted)
    {
        var type = typeof(User);
        var user = (User)Activator.CreateInstance(type, nonPublic: true)!;

        type.GetProperty("Id")?.SetValue(user, id);
        type.GetProperty("Email")?.SetValue(user, email);
        type.GetProperty("DisplayName")?.SetValue(user, displayName);
        type.GetProperty("IsDeleted")?.SetValue(user, isDeleted);

        return user;
    }
}