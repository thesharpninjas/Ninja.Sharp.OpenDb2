// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using Ninja.Sharp.OpenDb2.Tests.Fakes;
using System.Data;

namespace Ninja.Sharp.OpenDb2.Tests
{
    /// <summary>
    /// Tests the provider-independent transaction logic with an in-memory fake provider (no database, any OS).
    /// </summary>
    public class Db2TransactionBaseTests
    {
        [Fact]
        public void Commit_Should_Commit_Provider_Transaction()
        {
            using var connection = new FakeDbConnection();
            var provider = new FakeDbTransaction(connection, IsolationLevel.ReadCommitted);
            using var transaction = new FakeDb2Transaction(provider);

            transaction.Commit();

            Assert.True(provider.Committed);
            Assert.False(provider.RolledBack);
        }

        [Fact]
        public void Rollback_Should_Roll_Back_Provider_Transaction()
        {
            using var connection = new FakeDbConnection();
            var provider = new FakeDbTransaction(connection, IsolationLevel.ReadCommitted);
            using var transaction = new FakeDb2Transaction(provider);

            transaction.Rollback();

            Assert.True(provider.RolledBack);
            Assert.False(provider.Committed);
        }

        [Fact]
        public void Transaction_Should_Expose_Provider_Transaction()
        {
            using var connection = new FakeDbConnection();
            var provider = new FakeDbTransaction(connection, IsolationLevel.Serializable);
            using var transaction = new FakeDb2Transaction(provider);

            Assert.Same(provider, transaction.Transaction);
        }

        [Fact]
        public void Dispose_Should_Dispose_Provider_Transaction_And_Block_Further_Use()
        {
            using var connection = new FakeDbConnection();
            var provider = new FakeDbTransaction(connection, IsolationLevel.ReadCommitted);
            var transaction = new FakeDb2Transaction(provider);

            transaction.Dispose();
            transaction.Dispose(); // idempotent

            Assert.True(provider.IsDisposed);
            Assert.Throws<ObjectDisposedException>(() => transaction.Commit());
            Assert.Throws<ObjectDisposedException>(() => transaction.Rollback());
        }

        [Fact]
        public void Constructor_Should_Reject_Null_Provider_Transaction()
        {
            Assert.Throws<ArgumentNullException>(() => new FakeDb2Transaction(null!));
        }
    }
}
