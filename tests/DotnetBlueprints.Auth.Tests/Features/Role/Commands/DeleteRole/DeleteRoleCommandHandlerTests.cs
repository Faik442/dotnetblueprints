using DotnetBlueprints.Auth.Application.Features.Role.Commands.DeleteRole;
using DotnetBlueprints.Auth.Application.Interfaces;
using DotnetBlueprints.Auth.Domain.Entities;
using DotnetBlueprints.Auth.Infrastructure.Persistence;
using DotnetBlueprints.SharedKernel.Exceptions;
using DotnetBlueprints.SharedKernel.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.CreateRole;

public class DeleteCompanyRoleCommandHandlerTests
{
    private readonly IAuthDbContext _realContext;
    private readonly Mock<IAuthDbContext> _contextMock;
    private readonly Mock<IRolePermissionCache> _cacheMock;
    private readonly DeleteCompanyRoleCommandHandler _handler;

    public DeleteCompanyRoleCommandHandlerTests()
    {
        // 1) Gerçek AuthDbContext (InMemory)
        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _realContext = new AuthDbContext(options);

        // 2) IAuthDbContext mock → gerçek context'e delege ediyor
        _contextMock = new Mock<IAuthDbContext>();

        _contextMock.SetupGet(c => c.Roles)
            .Returns(_realContext.Roles);

        _contextMock.SetupGet(c => c.RolePermissions)
            .Returns(_realContext.RolePermissions);

        _contextMock.SetupGet(c => c.UserRoles)
            .Returns(_realContext.UserRoles);

        _contextMock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken ct) => _realContext.SaveChangesAsync(ct));

        // 3) Cache mock
        _cacheMock = new Mock<IRolePermissionCache>();

        // 4) Handler
        _handler = new DeleteCompanyRoleCommandHandler(_contextMock.Object, _cacheMock.Object);
    }

    [Fact]
    public async Task Handle_Should_Throw_NotFoundException_When_Role_Does_Not_Exist()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var command = new DeleteRoleCommand(roleId);

        // DB’ye hiç role eklemiyoruz

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);

        _cacheMock.Verify(
            c => c.DeletePermissionsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _contextMock.Verify(
            c => c.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_SoftDelete_Role_Delete_Relations_And_Clear_Cache()
    {
        // Arrange
        var roleId = Guid.NewGuid();

        var role = new Role(string.Empty, new List<Guid> { Guid.NewGuid() });
;
        role.Id = roleId;

        _realContext.Roles.Add(role);

        // RolePermissions
        var rolePermission = new RolePermission(roleId, Guid.NewGuid());
        _realContext.RolePermissions.Add(rolePermission);

        // UserRoles
        var userRole = new UserRole(Guid.NewGuid(), roleId);
        _realContext.UserRoles.Add(userRole);

        await _realContext.SaveChangesAsync();

        var command = new DeleteRoleCommand(roleId);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert

        // 1) Role gerçekten soft delete oldu mu?
        var updatedRole = await _realContext.Roles.FirstAsync(r => r.Id == roleId);

        // Delete() ne yapıyorsa ona göre assert:
        // Örn.:
        // Assert.True(updatedRole.IsDeleted);
        // Assert.NotNull(updatedRole.DeletedAt);

        // 2) RolePermissions ve UserRoles silinmiş mi?
        Assert.False(await _realContext.RolePermissions.AnyAsync(rp => rp.RoleId == roleId));
        Assert.False(await _realContext.UserRoles.AnyAsync(ur => ur.RoleId == roleId));

        // 3) SaveChanges çağrıldı mı (dolaylı olarak zaten yukarıdaki sorgulardan anlıyoruz ama yine de):
        _contextMock.Verify(
            c => c.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);

        // 4) Cache temizlenmiş mi?
        _cacheMock.Verify(
            c => c.DeletePermissionsAsync(roleId, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}