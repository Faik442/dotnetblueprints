using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using DotnetBlueprints.Auth.Application.Features.Role.Commands.CreateRole;
using DotnetBlueprints.Auth.Application.Interfaces;
using DotnetBlueprints.Auth.Domain.Entities;
using DotnetBlueprints.SharedKernel.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.CreateRole
{
    using PermissionEntity = DotnetBlueprints.Auth.Domain.Entities.Permission;
    using RoleEntity = DotnetBlueprints.Auth.Domain.Entities.Role;

    public class CreateCompanyRoleCommandHandlerTests
    {
        [Fact]
        public async Task Handle_WithValidPermissions_AddsRole_And_CachesPermissionKeys()
        {
            // Arrange
            var permId1 = Guid.NewGuid();
            var permId2 = Guid.NewGuid();

            var permissions = new List<PermissionEntity>
            {
                BuildPermission(permId1, " users.read "),   // başında/sonunda boşluk var
                BuildPermission(permId2, "OFFERS.WRITE")    // upper-case
            };

            var mockPermissionsSet = CreateMockDbSet(permissions);

            var mockContext = new Mock<IAuthDbContext>();
            mockContext.Setup(c => c.Permissions).Returns(mockPermissionsSet);
            mockContext.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()))
                       .ReturnsAsync(1);

            // Roles DbSet'i: sadece Add'i yakalamamız yeterli
            var mockRolesSet = new Mock<DbSet<RoleEntity>>();
            RoleEntity? capturedRole = null;
            mockRolesSet.Setup(r => r.Add(It.IsAny<RoleEntity>()))
                        .Callback<RoleEntity>(r => capturedRole = r);
            mockContext.Setup(c => c.Roles).Returns(mockRolesSet.Object);

            var mockCache = new Mock<IRolePermissionCache>();

            ISet<string>? cachedSet = null;
            Guid cachedRoleId = Guid.Empty;

            mockCache.Setup(c => c.SetPermissionsAsync(
                                It.IsAny<Guid>(),
                                It.IsAny<HashSet<string>>(),
                                It.IsAny<CancellationToken>()))
                     .Callback<Guid, ISet<string>, CancellationToken>((roleId, set, _) =>
                     {
                         cachedRoleId = roleId;
                         cachedSet = new HashSet<string>(set, StringComparer.OrdinalIgnoreCase);
                     })
                     .Returns(Task.CompletedTask);

            var handler = new CreateCompanyRoleCommandHandler(mockContext.Object, mockCache.Object);

            var command = new CreateRoleCommand(
                RoleName: "Agent",
                Permissions: new[] { permId1, permId2 }
            );

            // Act
            var resultRoleId = await handler.Handle(command, CancellationToken.None);

            // Assert
            Assert.NotEqual(Guid.Empty, resultRoleId);
            Assert.NotNull(capturedRole);
            Assert.Equal(resultRoleId, capturedRole!.Id);

            mockContext.Verify(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

            mockCache.Verify(c => c.SetPermissionsAsync(
                                  It.IsAny<Guid>(),
                                  It.IsAny<HashSet<string>>(),
                                  It.IsAny<CancellationToken>()),
                             Times.Once);

            Assert.Equal(capturedRole.Id, cachedRoleId);
            Assert.NotNull(cachedSet);

            var expected = new HashSet<string>(new[] { "users.read", "OFFERS.WRITE" }, StringComparer.OrdinalIgnoreCase);

            // finalSet ToHashSet(StringComparer.OrdinalIgnoreCase) olduğu için case-insensitive kontrol
            Assert.True(expected.SetEquals(cachedSet!), "Cached permission set does not match expected keys.");
        }

        [Fact]
        public async Task Handle_WithNonMatchingPermissions_StillCreatesRole_AndCachesEmptySet()
        {
            // Arrange
            var existingPermId = Guid.NewGuid();

            var permissions = new List<PermissionEntity>
            {
                BuildPermission(existingPermId, "users.read")
            };

            var mockPermissionsSet = CreateMockDbSet(permissions);

            var mockContext = new Mock<IAuthDbContext>();
            mockContext.Setup(c => c.Permissions).Returns(mockPermissionsSet);
            mockContext.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()))
                       .ReturnsAsync(1);

            var mockRolesSet = new Mock<DbSet<RoleEntity>>();
            RoleEntity? capturedRole = null;
            mockRolesSet.Setup(r => r.Add(It.IsAny<RoleEntity>()))
                        .Callback<RoleEntity>(r => capturedRole = r);
            mockContext.Setup(c => c.Roles).Returns(mockRolesSet.Object);

            var mockCache = new Mock<IRolePermissionCache>();

            ISet<string>? cachedSet = null;
            mockCache.Setup(c => c.SetPermissionsAsync(
                                It.IsAny<Guid>(),
                                It.IsAny<HashSet<string>>(),
                                It.IsAny<CancellationToken>()))
                     .Callback<Guid, ISet<string>, CancellationToken>((_, set, _) =>
                     {
                         cachedSet = new HashSet<string>(set, StringComparer.OrdinalIgnoreCase);
                     })
                     .Returns(Task.CompletedTask);

            var handler = new CreateCompanyRoleCommandHandler(mockContext.Object, mockCache.Object);

            var nonExistingPermId = Guid.NewGuid();
            var command = new CreateRoleCommand(
                RoleName: "Agent",
                Permissions: new[] { nonExistingPermId } // DB'de yok
            );

            // Act
            var resultRoleId = await handler.Handle(command, CancellationToken.None);

            // Assert
            Assert.NotEqual(Guid.Empty, resultRoleId);
            Assert.NotNull(capturedRole);
            Assert.Equal(resultRoleId, capturedRole!.Id);

            mockContext.Verify(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            mockCache.Verify(c => c.SetPermissionsAsync(
                                  It.IsAny<Guid>(),
                                  It.IsAny<HashSet<string>>(),
                                  It.IsAny<CancellationToken>()),
                             Times.Once);

            Assert.NotNull(cachedSet);
            Assert.Empty(cachedSet!); // Şu anki implementasyona göre boş set cache'leniyor
        }

        // --------- Helpers ---------

        private static PermissionEntity BuildPermission(Guid id, string key)
        {
            var type = typeof(PermissionEntity);

            // private parameterless ctor kullan
            var instance = (PermissionEntity)Activator.CreateInstance(type, nonPublic: true)!;

            var idProp = type.GetProperty("Id", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            idProp?.SetValue(instance, id);

            var keyProp = type.GetProperty("Key", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            keyProp?.SetValue(instance, key);

            return instance;
        }

        private static DbSet<PermissionEntity> CreateMockDbSet(IEnumerable<PermissionEntity> data)
        {
            var queryable = data.AsQueryable();

            var mockSet = new Mock<DbSet<PermissionEntity>>();

            mockSet.As<IAsyncEnumerable<PermissionEntity>>()
                .Setup(m => m.GetAsyncEnumerator(It.IsAny<CancellationToken>()))
                .Returns(new TestAsyncEnumerator<PermissionEntity>(queryable.GetEnumerator()));

            mockSet.As<IQueryable<PermissionEntity>>()
                .Setup(m => m.Provider)
                .Returns(new TestAsyncQueryProvider<PermissionEntity>(queryable.Provider));

            mockSet.As<IQueryable<PermissionEntity>>().Setup(m => m.Expression).Returns(queryable.Expression);
            mockSet.As<IQueryable<PermissionEntity>>().Setup(m => m.ElementType).Returns(queryable.ElementType);
            mockSet.As<IQueryable<PermissionEntity>>().Setup(m => m.GetEnumerator()).Returns(() => queryable.GetEnumerator());

            return mockSet.Object;
        }

        // EF Core async query helpers (ToListAsync vs Moq)
        private sealed class TestAsyncQueryProvider<TEntity> : IAsyncQueryProvider
        {
            private readonly IQueryProvider _inner;

            public TestAsyncQueryProvider(IQueryProvider inner)
            {
                _inner = inner;
            }

            public IQueryable CreateQuery(Expression expression)
                => new TestAsyncEnumerable<TEntity>(expression);

            public IQueryable<TElement> CreateQuery<TElement>(Expression expression)
                => new TestAsyncEnumerable<TElement>(expression);

            public object Execute(Expression expression)
                => _inner.Execute(expression);

            public TResult Execute<TResult>(Expression expression)
                => _inner.Execute<TResult>(expression);

            public IAsyncEnumerable<TResult> ExecuteAsync<TResult>(Expression expression)
                => new TestAsyncEnumerable<TResult>(expression);

            public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken)
            {
                var resultType = typeof(TResult).GetGenericArguments().First();
                var executeMethod = typeof(IQueryProvider)
                    .GetMethods()
                    .First(m => m.Name == nameof(IQueryProvider.Execute) && m.IsGenericMethod)
                    .MakeGenericMethod(resultType);

                var executionResult = executeMethod.Invoke(_inner, new object[] { expression });

                var fromResultMethod = typeof(Task)
                    .GetMethods()
                    .First(m => m.Name == nameof(Task.FromResult) && m.IsGenericMethod)
                    .MakeGenericMethod(resultType);

                return (TResult)fromResultMethod.Invoke(null, new[] { executionResult })!;
            }
        }

        private sealed class TestAsyncEnumerable<T> :
            EnumerableQuery<T>, IAsyncEnumerable<T>, IQueryable<T>
        {
            public TestAsyncEnumerable(IEnumerable<T> enumerable)
                : base(enumerable)
            {
            }

            public TestAsyncEnumerable(Expression expression)
                : base(expression)
            {
            }

            public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
                => new TestAsyncEnumerator<T>(this.AsEnumerable().GetEnumerator());

            IQueryProvider IQueryable.Provider
                => new TestAsyncQueryProvider<T>(this);
        }

        private sealed class TestAsyncEnumerator<T> : IAsyncEnumerator<T>
        {
            private readonly IEnumerator<T> _inner;

            public TestAsyncEnumerator(IEnumerator<T> inner)
            {
                _inner = inner;
            }

            public T Current => _inner.Current;

            public ValueTask DisposeAsync()
            {
                _inner.Dispose();
                return ValueTask.CompletedTask;
            }

            public ValueTask<bool> MoveNextAsync()
                => new ValueTask<bool>(_inner.MoveNext());
        }
    }
}
