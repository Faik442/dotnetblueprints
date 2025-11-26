using DotnetBlueprints.Auth.Application.Features.User.Commands.AssignRoleToUserInCompany;
using DotnetBlueprints.Auth.Application.Interfaces;
using DotnetBlueprints.Auth.Domain.Entities;
using DotnetBlueprints.Auth.Infrastructure.Persistence;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.AssignRoleToUserInCompany;

public class AssignRoleToUserInCompanyCommandHandlerTests
{
    private readonly AuthDbContext _context;
    private readonly AssignRoleToUserInCompanyCommandHandler _handler;

    public AssignRoleToUserInCompanyCommandHandlerTests()
    {
        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new AuthDbContext(options);
        _handler = new AssignRoleToUserInCompanyCommandHandler(_context);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_User_Not_Found()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        var command = new AssignRoleToUserCommand(
            UserId: userId,
            RoleIds: new() { roleId }
        );

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(act);
    }

    [Fact]
    public async Task Handle_Should_Add_Roles_To_User_And_SaveChanges()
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

        await _context.SaveChangesAsync();

        var command = new AssignRoleToUserCommand(
            UserId: userId,
            RoleIds: new() { roleId1, roleId2 }
        );

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var updatedUser = await _context.Users
            .Include(u => u.UserRoles)
            .FirstAsync(u => u.Id == userId);

        // Burada property isimleri senin domain'ine göre değişebilir:
        Assert.NotNull(updatedUser.UserRoles);
        Assert.True(updatedUser.UserRoles.Any(ur => ur.RoleId == roleId1));
        Assert.True(updatedUser.UserRoles.Any(ur => ur.RoleId == roleId2));
    }

    // --- Helper'lar ---

    private static User CreateUser(Guid id)
    {
        // Senin User entity'ne göre uyarlayacaksın.
        // Public ctor'un varsa onu kullan:
        //
        // var user = new User(companyId, email, displayName, ...);
        // user.Id = id;
        // return user;
        //
        // Private ctor ise quick&dirty reflection ile:
        var type = typeof(User);
        var user = (User)Activator.CreateInstance(type, nonPublic: true)!;

        var idProp = type.GetProperty("Id");
        idProp?.SetValue(user, id);

        return user;
    }

    private static Role CreateRole(Guid id)
    {
        var type = typeof(Role);
        var role = (Role)Activator.CreateInstance(type, nonPublic: true)!;

        var idProp = type.GetProperty("Id");
        idProp?.SetValue(role, id);

        return role;
    }
}