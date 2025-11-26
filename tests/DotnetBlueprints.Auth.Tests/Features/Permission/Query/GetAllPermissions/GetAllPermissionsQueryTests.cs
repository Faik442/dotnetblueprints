using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using DotnetBlueprints.Auth.Application.Features.Permission.Query.GetAllPermissions;
using DotnetBlueprints.Auth.Application.Interfaces;
using DotnetBlueprints.Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Permission.Query.GetAllPermissions
{
    public class GetAllPermissionsQueryHandlerTests
    {
        [Fact]
        public async Task Handle_Returns_All_Permissions_Sorted_By_Key()
        {
            // Arrange
            var permissions = new List<DotnetBlueprints.Auth.Domain.Entities.Permission>
            {
                BuildPermission("users.read", "Read users"),
                BuildPermission("offers.write", "Write offers"),
                BuildPermission("offers.read", null) // description null -> dto Description = Key olmalı
            };

            var mockSet = CreateMockDbSet(permissions);

            var mockContext = new Mock<IAuthDbContext>();
            mockContext.Setup(c => c.Permissions).Returns(mockSet);

            var handler = new GetAllPermissionsQueryHandler(mockContext.Object);

            // Act
            var result = await handler.Handle(new GetAllPermissionsQuery(), CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(3, result.Count);

            var orderedKeys = result.Select(r => r.Key).ToArray();
            Assert.Equal(new[] { "offers.read", "offers.write", "users.read" }, orderedKeys);

            // Description null ise Key ile doldurulmuş olmalı
            var offersRead = result.Single(r => r.Key == "offers.read");
            Assert.Equal("offers.read", offersRead.Description);

            var usersRead = result.Single(r => r.Key == "users.read");
            Assert.Equal("Read users", usersRead.Description);
        }

        [Fact]
        public async Task Handle_Returns_Empty_When_No_Permissions()
        {
            // Arrange
            var permissions = new List<DotnetBlueprints.Auth.Domain.Entities.Permission>(); // boş liste
            var mockSet = CreateMockDbSet(permissions);

            var mockContext = new Mock<IAuthDbContext>();
            mockContext.Setup(c => c.Permissions).Returns(mockSet);

            var handler = new GetAllPermissionsQueryHandler(mockContext.Object);

            // Act
            var result = await handler.Handle(new GetAllPermissionsQuery(), CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result);
        }

        // ---- Helper: Permission nesnesi reflection ile oluşturma ----

        private static DotnetBlueprints.Auth.Domain.Entities.Permission BuildPermission(string key, string? description = null)
        {
            var type = typeof(DotnetBlueprints.Auth.Domain.Entities.Permission);

            // private parameterless ctor'u da kullanabilsin diye nonPublic:true
            var instance = (DotnetBlueprints.Auth.Domain.Entities.Permission)Activator.CreateInstance(type, nonPublic: true)!;

            var keyProp = type.GetProperty("Key", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            keyProp?.SetValue(instance, key);

            var descProp = type.GetProperty("Description", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            descProp?.SetValue(instance, description);

            return instance;
        }

        // ---- Helper: Async destekli mock DbSet ----

        private static DbSet<DotnetBlueprints.Auth.Domain.Entities.Permission> CreateMockDbSet(IEnumerable<DotnetBlueprints.Auth.Domain.Entities.Permission> data)
        {
            var queryable = data.AsQueryable();

            var mockSet = new Mock<DbSet<DotnetBlueprints.Auth.Domain.Entities.Permission>>();

            mockSet.As<IAsyncEnumerable<DotnetBlueprints.Auth.Domain.Entities.Permission>>()
                .Setup(m => m.GetAsyncEnumerator(It.IsAny<CancellationToken>()))
                .Returns(new TestAsyncEnumerator<DotnetBlueprints.Auth.Domain.Entities.Permission>(queryable.GetEnumerator()));

            mockSet.As<IQueryable<DotnetBlueprints.Auth.Domain.Entities.Permission>>()
                .Setup(m => m.Provider)
                .Returns(new TestAsyncQueryProvider<DotnetBlueprints.Auth.Domain.Entities.Permission>(queryable.Provider));

            mockSet.As<IQueryable<DotnetBlueprints.Auth.Domain.Entities.Permission>>().Setup(m => m.Expression).Returns(queryable.Expression);
            mockSet.As<IQueryable<DotnetBlueprints.Auth.Domain.Entities.Permission>>().Setup(m => m.ElementType).Returns(queryable.ElementType);
            mockSet.As<IQueryable<DotnetBlueprints.Auth.Domain.Entities.Permission>>().Setup(m => m.GetEnumerator()).Returns(() => queryable.GetEnumerator());

            return mockSet.Object;
        }

        // ---- Async query provider / enumerator implementasyonları ----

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
                // ToListAsync vb. çağrıları senkron çalıştırıp Task.FromResult ile wrap ediyoruz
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
