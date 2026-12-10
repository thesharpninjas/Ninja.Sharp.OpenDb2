// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using OpenDb2.Drivers;
using OpenDb2.Interfaces;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

namespace Ninja.Sharp.OpenDb2.Tests
{
    /// <summary>
    /// Tests the provider-independent connection logic with an in-memory fake provider (no database, any OS).
    /// </summary>
    public class Db2ConnectionBaseTests
    {
        [Fact]
        public async Task Open_Should_Open_A_Closed_Connection()
        {
            using var fake = new FakeDbConnection();
            using var connection = new TestConnection(fake);

            await connection.Open(TestContext.Current.CancellationToken);

            Assert.Equal(ConnectionState.Open, fake.State);
            Assert.Equal(1, fake.OpenCount);
        }

        [Fact]
        public async Task Open_Should_Be_A_NoOp_When_Already_Open()
        {
            using var fake = new FakeDbConnection();
            using var connection = new TestConnection(fake);

            await connection.Open(TestContext.Current.CancellationToken);
            await connection.Open(TestContext.Current.CancellationToken);

            Assert.Equal(ConnectionState.Open, fake.State);
            Assert.Equal(1, fake.OpenCount);
        }

        [Fact]
        public async Task Open_Should_Reopen_A_Broken_Connection()
        {
            using var fake = new FakeDbConnection();
            using var connection = new TestConnection(fake);
            fake.SetState(ConnectionState.Broken);

            await connection.Open(TestContext.Current.CancellationToken);

            Assert.Equal(ConnectionState.Open, fake.State);
            Assert.Equal(1, fake.CloseCount);
            Assert.Equal(1, fake.OpenCount);
        }

        [Fact]
        public async Task Open_Should_Open_Again_After_Close()
        {
            using var fake = new FakeDbConnection();
            using var connection = new TestConnection(fake);

            await connection.Open(TestContext.Current.CancellationToken);
            await connection.Close();
            await connection.Open(TestContext.Current.CancellationToken);

            Assert.Equal(ConnectionState.Open, fake.State);
            Assert.Equal(2, fake.OpenCount);
        }

        [Fact]
        public async Task Open_Should_Throw_After_Dispose()
        {
            var fake = new FakeDbConnection();
            var connection = new TestConnection(fake);

            connection.Dispose();

            await Assert.ThrowsAsync<ObjectDisposedException>(() => connection.Open(TestContext.Current.CancellationToken));
            Assert.True(fake.IsDisposed);
        }

        private sealed class TestConnection(FakeDbConnection connection)
            : Db2ConnectionBase<FakeDbConnection, DbCommand, DbTransaction>(connection)
        {
            protected override IDb2Transaction BeginTransactionCore() => throw new NotSupportedException();

            protected override IDb2Command CreateCommandCore(string commandText, CommandType commandType) => throw new NotSupportedException();

            protected override IDb2Command CreateCommandCore(string commandText, CommandType commandType, IDb2Transaction transaction) => throw new NotSupportedException();
        }

        private sealed class FakeDbConnection : DbConnection
        {
            private ConnectionState _state = ConnectionState.Closed;

            public int OpenCount { get; private set; }

            public int CloseCount { get; private set; }

            public bool IsDisposed { get; private set; }

            public void SetState(ConnectionState state) => _state = state;

            [AllowNull]
            public override string ConnectionString { get; set; } = string.Empty;

            public override string Database => "FAKE";

            public override string DataSource => "fake";

            public override string ServerVersion => "0";

            public override ConnectionState State => _state;

            public override void Open()
            {
                if (_state == ConnectionState.Open)
                    throw new InvalidOperationException("The connection is already open.");

                _state = ConnectionState.Open;
                OpenCount++;
            }

            public override void Close()
            {
                _state = ConnectionState.Closed;
                CloseCount++;
            }

            public override void ChangeDatabase(string databaseName) => throw new NotSupportedException();

            protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => throw new NotSupportedException();

            protected override DbCommand CreateDbCommand() => throw new NotSupportedException();

            protected override void Dispose(bool disposing)
            {
                IsDisposed = true;
                base.Dispose(disposing);
            }
        }
    }
}
