// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using Moq;
using OpenDb2.Enums;
using OpenDb2.Interfaces;
using System.Data;

namespace Ninja.Sharp.OpenDb2.Tests
{
    public class Db2CommandExtensionsTests
    {
        [Fact]
        public void AddParam_With_Precision_Should_Delegate_To_IDb2PrecisionCommand()
        {
            var command = new Mock<IDb2Command>();
            var precision = command.As<IDb2PrecisionCommand>();

            command.Object.AddParam("AMOUNT", Db2Type.Decimal, 10, 2, 12.34m);

            precision.Verify(p => p.AddParam("AMOUNT", Db2Type.Decimal, 10, 2, 12.34m), Times.Once);
        }

        [Fact]
        public void AddParam_With_Precision_Should_Throw_NotSupportedException_When_Capability_Is_Missing()
        {
            var command = new Mock<IDb2Command>();

            Assert.Throws<NotSupportedException>(() =>
                command.Object.AddParam("AMOUNT", Db2Type.Decimal, 10, 2, 12.34m));
        }

        [Fact]
        public void AddParam_With_Precision_Should_Throw_ArgumentNullException_When_Command_Is_Null()
        {
            IDb2Command? command = null;

            Assert.Throws<ArgumentNullException>(() =>
                command!.AddParam("AMOUNT", Db2Type.Decimal, 10, 2, 12.34m));
        }

        // ---- IDb2ExtendedCommand (as seen by code that mocks IDb2Command) -----------------

        [Fact]
        public async Task ExecuteScalar_Should_Delegate_To_IDb2ExtendedCommand_And_Convert()
        {
            var command = new Mock<IDb2Command>();
            command.As<IDb2ExtendedCommand>()
                .Setup(c => c.ExecuteScalar(It.IsAny<CancellationToken>()))
                .ReturnsAsync(5L);

            Assert.Equal(5L, await command.Object.ExecuteScalar(TestContext.Current.CancellationToken));
            Assert.Equal(5, await command.Object.ExecuteScalar<int>(TestContext.Current.CancellationToken));
        }

        [Fact]
        public void CommandTimeout_Extensions_Should_Delegate_To_IDb2ExtendedCommand()
        {
            var command = new Mock<IDb2Command>();
            var extended = command.As<IDb2ExtendedCommand>();
            extended.SetupProperty(c => c.CommandTimeout, 30);

            command.Object.SetCommandTimeout(90);

            Assert.Equal(90, command.Object.GetCommandTimeout());
            extended.VerifySet(c => c.CommandTimeout = 90, Times.Once);
        }

        [Fact]
        public async Task Extended_Command_Extensions_Should_Throw_NotSupportedException_When_Capability_Is_Missing()
        {
            var command = new Mock<IDb2Command>().Object;

            await Assert.ThrowsAsync<NotSupportedException>(() => command.ExecuteScalar(TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<NotSupportedException>(() => command.ExecuteScalar<int>(TestContext.Current.CancellationToken));
            Assert.Throws<NotSupportedException>(() => command.SetCommandTimeout(10));
            Assert.Throws<NotSupportedException>(() => command.GetCommandTimeout());
        }

        [Fact]
        public void SetCommandTimeout_Should_Reject_Negative_Values_Before_Delegating()
        {
            var command = new Mock<IDb2Command>();
            var extended = command.As<IDb2ExtendedCommand>();

            Assert.Throws<ArgumentOutOfRangeException>(() => command.Object.SetCommandTimeout(-5));
            extended.VerifySet(c => c.CommandTimeout = It.IsAny<int>(), Times.Never);
        }

        [Fact]
        public async Task Extended_Command_Extensions_Should_Throw_ArgumentNullException_When_Command_Is_Null()
        {
            IDb2Command command = null!;

            await Assert.ThrowsAsync<ArgumentNullException>(() => command.ExecuteScalar(TestContext.Current.CancellationToken));
            Assert.Throws<ArgumentNullException>(() => command.GetCommandTimeout());
        }

        // ---- IDb2ExtendedConnection ------------------------------------------------------

        [Fact]
        public void Connection_Extensions_Should_Delegate_To_IDb2ExtendedConnection()
        {
            var connection = new Mock<IDb2Connection>();
            var extended = connection.As<IDb2ExtendedConnection>();
            var transaction = new Mock<IDb2Transaction>().Object;
            var dbConnection = new Mock<System.Data.Common.DbConnection>().Object;
            extended.Setup(c => c.BeginTransaction(IsolationLevel.Serializable)).Returns(transaction);
            extended.SetupGet(c => c.DbConnection).Returns(dbConnection);

            Assert.Same(transaction, connection.Object.BeginTransaction(IsolationLevel.Serializable));
            Assert.Same(dbConnection, connection.Object.GetDbConnection());
        }

        [Fact]
        public void Connection_Extensions_Should_Throw_NotSupportedException_When_Capability_Is_Missing()
        {
            var connection = new Mock<IDb2Connection>().Object;

            Assert.Throws<NotSupportedException>(() => connection.BeginTransaction(IsolationLevel.ReadCommitted));
            Assert.Throws<NotSupportedException>(() => connection.GetDbConnection());
        }

        [Fact]
        public void Connection_Extensions_Should_Throw_ArgumentNullException_When_Connection_Is_Null()
        {
            IDb2Connection connection = null!;

            Assert.Throws<ArgumentNullException>(() => connection.BeginTransaction(IsolationLevel.ReadCommitted));
            Assert.Throws<ArgumentNullException>(() => connection.GetDbConnection());
        }
    }
}
