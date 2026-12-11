// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using Moq;
using Ninja.Sharp.OpenDb2.Tests.Fakes;
using OpenDb2.Interfaces;
using System.Data;

namespace Ninja.Sharp.OpenDb2.Tests
{
    /// <summary>
    /// Tests the provider-independent connection logic with an in-memory fake provider (no database, any OS).
    /// </summary>
    public class Db2ConnectionBaseTests
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        // ---- Open / Close ----------------------------------------------------------------

        [Fact]
        public async Task Open_Should_Open_A_Closed_Connection()
        {
            using var fake = new FakeDbConnection();
            using var connection = new FakeDb2Connection(fake);

            await connection.Open(Ct);

            Assert.Equal(ConnectionState.Open, fake.State);
            Assert.Equal(1, fake.OpenCount);
        }

        [Fact]
        public async Task Open_Should_Be_A_NoOp_When_Already_Open()
        {
            using var fake = new FakeDbConnection();
            using var connection = new FakeDb2Connection(fake);

            await connection.Open(Ct);
            await connection.Open(Ct);

            Assert.Equal(ConnectionState.Open, fake.State);
            Assert.Equal(1, fake.OpenCount);
        }

        [Fact]
        public async Task Open_Should_Reopen_A_Broken_Connection()
        {
            using var fake = new FakeDbConnection();
            using var connection = new FakeDb2Connection(fake);
            fake.SetState(ConnectionState.Broken);

            await connection.Open(Ct);

            Assert.Equal(ConnectionState.Open, fake.State);
            Assert.Equal(1, fake.CloseCount);
            Assert.Equal(1, fake.OpenCount);
        }

        [Fact]
        public async Task Open_Should_Open_Again_After_Close()
        {
            using var fake = new FakeDbConnection();
            using var connection = new FakeDb2Connection(fake);

            await connection.Open(Ct);
            await connection.Close();
            await connection.Open(Ct);

            Assert.Equal(ConnectionState.Open, fake.State);
            Assert.Equal(2, fake.OpenCount);
        }

        [Fact]
        public async Task Members_Should_Throw_After_Dispose_And_Dispose_Provider_Connection()
        {
            var fake = new FakeDbConnection();
            var connection = new FakeDb2Connection(fake);
            IDb2Connection db2Connection = connection;

            connection.Dispose();
            connection.Dispose(); // idempotent

            Assert.True(fake.IsDisposed);
            await Assert.ThrowsAsync<ObjectDisposedException>(() => connection.Open(Ct));
            await Assert.ThrowsAsync<ObjectDisposedException>(() => connection.Close());
            Assert.Throws<ObjectDisposedException>(() => connection.DbConnection);
            Assert.Throws<ObjectDisposedException>(() => db2Connection.BeginTransaction());
            Assert.Throws<ObjectDisposedException>(() => db2Connection.BeginTransaction(IsolationLevel.Serializable));
            Assert.Throws<ObjectDisposedException>(() => db2Connection.CreateCommand("Q", CommandType.Text));
        }

        // ---- Commands and transactions ---------------------------------------------------

        [Fact]
        public void CreateCommand_Should_Set_Text_Type_And_Connection()
        {
            using var fake = new FakeDbConnection();
            using IDb2Connection connection = new FakeDb2Connection(fake);

            using var command = (FakeDb2Command)connection.CreateCommand("MYSCHEMA.PROC", CommandType.StoredProcedure);

            Assert.Equal("MYSCHEMA.PROC", command.Provider.CommandText);
            Assert.Equal(CommandType.StoredProcedure, command.Provider.CommandType);
            Assert.Same(fake, command.Provider.Connection);
            Assert.Null(command.Provider.Transaction);
        }

        [Fact]
        public void CreateCommand_With_Transaction_Should_Enlist_The_Command()
        {
            using var fake = new FakeDbConnection();
            using IDb2Connection connection = new FakeDb2Connection(fake);
            using var transaction = connection.BeginTransaction();

            using var command = (FakeDb2Command)connection.CreateCommand("Q", CommandType.Text, transaction);

            Assert.Same(transaction.Transaction, command.Provider.Transaction);
        }

        [Fact]
        public void CreateCommand_With_Transaction_Of_Another_Connection_Should_Throw_InvalidOperationException()
        {
            using var fake1 = new FakeDbConnection();
            using var fake2 = new FakeDbConnection();
            using IDb2Connection connection1 = new FakeDb2Connection(fake1);
            using IDb2Connection connection2 = new FakeDb2Connection(fake2);
            using var foreignTransaction = connection2.BeginTransaction();

            Assert.Throws<InvalidOperationException>(() =>
                connection1.CreateCommand("Q", CommandType.Text, foreignTransaction));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CreateCommand_With_Completed_Transaction_Should_Throw_InvalidOperationException(bool commit)
        {
            using var fake = new FakeDbConnection();
            using IDb2Connection connection = new FakeDb2Connection(fake);
            using var transaction = connection.BeginTransaction();

            if (commit) transaction.Commit();
            else transaction.Rollback();

            Assert.Throws<InvalidOperationException>(() =>
                connection.CreateCommand("Q", CommandType.Text, transaction));
        }

        [Fact]
        public void CreateCommand_With_Transaction_Of_Another_Provider_Should_Throw_ArgumentException()
        {
            using var fake = new FakeDbConnection();
            using IDb2Connection connection = new FakeDb2Connection(fake);
            var transaction = new Mock<IDb2Transaction>();
            transaction.SetupGet(t => t.Transaction).Returns(new Mock<IDbTransaction>().Object);

            Assert.Throws<ArgumentException>(() =>
                connection.CreateCommand("Q", CommandType.Text, transaction.Object));
        }

        [Fact]
        public void CreateCommand_With_Null_Transaction_Should_Throw_ArgumentNullException()
        {
            using var fake = new FakeDbConnection();
            using IDb2Connection connection = new FakeDb2Connection(fake);

            Assert.Throws<ArgumentNullException>(() =>
                connection.CreateCommand("Q", CommandType.Text, null!));
        }

        // ---- 1.4.0 capabilities ----------------------------------------------------------

        [Theory]
        [InlineData(IsolationLevel.ReadUncommitted)]
        [InlineData(IsolationLevel.ReadCommitted)]
        [InlineData(IsolationLevel.RepeatableRead)]
        [InlineData(IsolationLevel.Serializable)]
        public void BeginTransaction_With_IsolationLevel_Should_Pass_It_To_The_Provider(IsolationLevel isolationLevel)
        {
            using var fake = new FakeDbConnection();
            using IDb2Connection connection = new FakeDb2Connection(fake);

            using var transaction = connection.BeginTransaction(isolationLevel);

            Assert.Equal(isolationLevel, fake.LastIsolationLevel);
            Assert.Equal(isolationLevel, transaction.Transaction.IsolationLevel);
        }

        [Fact]
        public void BeginTransaction_With_IsolationLevel_Should_Throw_NotSupported_When_Derived_Class_Does_Not_Override_It()
        {
            using var fake = new FakeDbConnection();
            using IDb2Connection connection = new LegacyFakeDb2Connection(fake);

            Assert.Throws<NotSupportedException>(() => connection.BeginTransaction(IsolationLevel.Serializable));
        }

        [Fact]
        public void GetDbConnection_Should_Return_The_Provider_Connection()
        {
            using var fake = new FakeDbConnection();
            using IDb2Connection connection = new FakeDb2Connection(fake);

            Assert.Same(fake, connection.GetDbConnection());
        }
    }
}
