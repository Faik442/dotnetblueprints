using DotnetBlueprints.Auth.Application.Features.Role.Commands.SetRolePermission;
using DotnetBlueprints.Auth.Application.Interfaces;
using DotnetBlueprints.Auth.Domain.Entities;
using DotnetBlueprints.Auth.Infrastructure.Persistence;
using DotnetBlueprints.SharedKernel.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Nest;
using System.Collections.Immutable;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.SetRolePermission;

public class SetRolePermissionsCommandHandlerTests
{
    private readonly AuthDbContext _realContext;
    private readonly Mock<IAuthDbContext> _contextMock;
    private readonly Mock<IRolePermissionCache> _cacheMock;
    private readonly SetRolePermissionsCommandHandler _handler;

    public SetRolePermissionsCommandHandlerTests()
    {
        // EF Core InMemory – test DB
        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _realContext = new AuthDbContext(options);

        // IAuthDbContext mock → gerçek context’e delege ediyor
        _contextMock = new Mock<IAuthDbContext>();

        _contextMock.SetupGet(c => c.Roles)
            .Returns(_realContext.Roles);

        _contextMock.SetupGet(c => c.Permissions)
            .Returns(_realContext.Permissions);

        _contextMock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken ct) => _realContext.SaveChangesAsync(ct));

        _cacheMock = new Mock<IRolePermissionCache>();

        _handler = new SetRolePermissionsCommandHandler(_contextMock.Object, _cacheMock.Object);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_Role_Not_Found()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var permId = Guid.NewGuid();

        var command = new SetRolePermissionsCommand(
            roleId,
            new[] { permId }
        );

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await Assert.ThrowsAnyAsync<Exception>(act);

        _cacheMock.Verify(
            c => c.SetPermissionsAsync(It.IsAny<Guid>(), It.IsAny<HashSet<string>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_Throw_Validation_When_AllowEmpty_False_And_Empty_List()
    {
        // Arrange – önce role yarat
        var roleId = Guid.NewGuid();

        var role = CreateRole(roleId);
        _realContext.Roles.Add(role);
        await _realContext.SaveChangesAsync();

        var command = new SetRolePermissionsCommand(
            roleId,
            Array.Empty<Guid>()
        )
        {
            AllowEmpty = false
        };

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ValidationException>(act);

        _cacheMock.Verify(
            c => c.SetPermissionsAsync(It.IsAny<Guid>(), It.IsAny<HashSet<string>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_Throw_Validation_When_Some_Permissions_Not_Found()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var existingPermId = Guid.NewGuid();
        var missingPermId = Guid.NewGuid();

        var role = CreateRole(roleId);
        _realContext.Roles.Add(role);

        // Sadece 1 permission ekliyoruz
        var perm = CreatePermission(existingPermId, "PERM_EXISTING");
        _realContext.Permissions.Add(perm);

        await _realContext.SaveChangesAsync();

        var command = new SetRolePermissionsCommand(
            roleId,
            new[] { existingPermId, missingPermId } // 2 ID gönderiyoruz, DB’de 1 tanesi var
        );

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ValidationException>(act);

        _cacheMock.Verify(
            c => c.SetPermissionsAsync(It.IsAny<Guid>(), It.IsAny<HashSet<string>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_Update_Permissions_And_Set_Cache()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var permId1 = Guid.NewGuid();
        var permId2 = Guid.NewGuid();

        var role = CreateRole(roleId);
        _realContext.Roles.Add(role);

        // Permission'lar
        var perm1 = CreatePermission(permId1, "PERM_READ");
        var perm2 = CreatePermission(permId2, "PERM_WRITE");

        _realContext.Permissions.AddRange(perm1, perm2);
        await _realContext.SaveChangesAsync();

        var command = new SetRolePermissionsCommand(
            roleId,
            new[] { permId1, permId2 }
        )
        {
            AllowEmpty = true
        };

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _contextMock.Verify(
            c => c.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _cacheMock.Verify(
            c => c.SetPermissionsAsync(
                roleId,
                It.Is<HashSet<string>>(set =>
                    set.Count == 2 &&
                    set.Contains("PERM_READ") &&
                    set.Contains("PERM_WRITE")),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static Role CreateRole(Guid roleId)
    {
        var role = (Role)Activator.CreateInstance(typeof(Role), nonPublic: true)!;
        typeof(Role).GetProperty("Id")!.SetValue(role, roleId);
        return role;
    }

    private static DotnetBlueprints.Auth.Domain.Entities.Permission CreatePermission(Guid id, string key)
    {
        var perm = (DotnetBlueprints.Auth.Domain.Entities.Permission)Activator.CreateInstance(typeof(DotnetBlueprints.Auth.Domain.Entities.Permission), nonPublic: true)!;
        typeof(DotnetBlueprints.Auth.Domain.Entities.Permission).GetProperty("Id")!.SetValue(perm, id);
        typeof(DotnetBlueprints.Auth.Domain.Entities.Permission).GetProperty("Key")!.SetValue(perm, key);
        return perm;
    }
}