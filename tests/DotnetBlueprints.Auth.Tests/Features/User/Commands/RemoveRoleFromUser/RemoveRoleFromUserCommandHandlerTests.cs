using DotnetBlueprints.Auth.Application.Features.User.Commands.RemoveRoleFromUserInCompany;
using DotnetBlueprints.Auth.Application.Interfaces;
using DotnetBlueprints.Auth.Domain.Entities;
using DotnetBlueprints.Auth.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.RemoveRoleFromUserInCompany;

public class RemoveRoleFromUserInCompanyCommandHandlerTests
{
    private readonly AuthDbContext _context;
    private readonly RemoveRoleFromUserInCompanyCommandHandler _handler;

    public RemoveRoleFromUserInCompanyCommandHandlerTests()
    {
        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new AuthDbContext(options);
        _handler = new RemoveRoleFromUserInCompanyCommandHandler(_context);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_UserRoles_Not_Found()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        var command = new RemoveRoleFromUserCommand(
            UserId: userId,
            RoleIds: new() { roleId }
        );

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(act);
    }

    [Fact]
    public async Task Handle_Should_Remove_UserRoles_And_SaveChanges()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var roleId1 = Guid.NewGuid();
        var roleId2 = Guid.NewGuid();

        // User ekle
        var user = CreateUser(userId);
        _context.Users.Add(user);

        // Roller ekle
        var role1 = CreateRole(roleId1);
        var role2 = CreateRole(roleId2);
        _context.Roles.AddRange(role1, role2);

        // UserRoles ekle
        var ur1 = CreateUserRole(userId, roleId1);
        var ur2 = CreateUserRole(userId, roleId2);
        _context.UserRoles.AddRange(ur1, ur2);

        await _context.SaveChangesAsync();

        var command = new RemoveRoleFromUserCommand(
            UserId: userId,
            RoleIds: new() { roleId1, roleId2 }
        );

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var remaining = await _context.UserRoles
            .Where(ur => ur.UserId == userId)
            .ToListAsync();

        Assert.Empty(remaining);
    }

    // --- Helper'lar ---

    private static User CreateUser(Guid id)
    {
        var type = typeof(User);
        var user = (User)Activator.CreateInstance(type, nonPublic: true)!;

        type.GetProperty("Id")?.SetValue(user, id);

        return user;
    }

    private static Role CreateRole(Guid id)
    {
        var type = typeof(Role);
        var role = (Role)Activator.CreateInstance(type, nonPublic: true)!;

        type.GetProperty("Id")?.SetValue(role, id);

        return role;
    }

    private static UserRole CreateUserRole(Guid userId, Guid roleId)
    {
        var type = typeof(UserRole);
        var userRole = (UserRole)Activator.CreateInstance(type, nonPublic: true)!;

        type.GetProperty("UserId")?.SetValue(userRole, userId);
        type.GetProperty("RoleId")?.SetValue(userRole, roleId);

        return userRole;
    }
}