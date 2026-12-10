// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using IBM.Data.Db2;
using Moq;
using Ninja.Sharp.OpenDb2.Tests.Attribute;
using OpenDb2.Drivers.Linux;
using OpenDb2.Enums;
using OpenDb2.Interfaces;
using System.Data;

namespace Ninja.Sharp.OpenDb2.Tests
{
    /// <summary>
    /// Tests for the Linux (IBM.Data.Db2) driver wrappers that do not require a live DB2 instance.
    /// </summary>
    /// <remarks>
    /// The IBM managed command, parameter and adapter types do not load the native CLI driver, so the command tests
    /// run on every OS. <see cref="DB2Connection"/> loads <c>libdb2.so</c>, so connection tests run on Linux only.
    /// </remarks>
    public class LnxDb2DriverTests
    {
        private const string TestConnectionString = "Server=localhost:50000;Database=TESTDB;UID=user;PWD=secret;";

        // ---- Command (any OS) ------------------------------------------------------------

        [Fact]
        public void AddParam_With_Null_Value_Should_Store_DBNull()
        {
            using var command = new LnxDb2Command(new DB2Command());

            command.AddParam("P1", null);
            command.AddParam("P2", Db2Type.VarChar, null);
            command.AddParam("P3", Db2Type.VarChar, 10, null);
            command.AddParam("P4", LnxDb2Type.VarChar, null);

            Assert.Equal(DBNull.Value, command.ReadParam("P1"));
            Assert.Equal(DBNull.Value, command.ReadParam("P2"));
            Assert.Equal(DBNull.Value, command.ReadParam("P3"));
            Assert.Equal(DBNull.Value, command.ReadParam("P4"));
        }

        [Theory]
        [InlineData(Db2Type.Timestamp, DB2Type.Timestamp)]
        [InlineData(Db2Type.Clob, DB2Type.Clob)]
        [InlineData(Db2Type.Blob, DB2Type.Blob)]
        [InlineData(Db2Type.Xml, DB2Type.Xml)]
        [InlineData(Db2Type.Graphic, DB2Type.Graphic)]
        [InlineData(Db2Type.VarGraphic, DB2Type.VarGraphic)]
        [InlineData(Db2Type.DbClob, DB2Type.DbClob)]
        public void AddParam_With_Db2Type_Should_Map_To_DB2Type(Db2Type type, DB2Type expected)
        {
            using var db2Command = new DB2Command();
            using var command = new LnxDb2Command(db2Command);

            command.AddParam("P1", type, "x");

            Assert.Equal(expected, db2Command.Parameters["P1"].DB2Type);
        }

        [Fact]
        public void AddParam_With_Size_And_Direction_Should_Configure_Parameter()
        {
            using var db2Command = new DB2Command();
            using var command = new LnxDb2Command(db2Command);

            command.AddParam("P1", Db2Type.VarChar, 250, ParameterDirection.Output);
            command.AddParam("P2", LnxDb2Type.Char, 5, "abcde");
            command.AddParam("P3", LnxDb2Type.Integer, 4, ParameterDirection.ReturnValue);

            Assert.Equal(DB2Type.VarChar, db2Command.Parameters["P1"].DB2Type);
            Assert.Equal(250, db2Command.Parameters["P1"].Size);
            Assert.Equal(ParameterDirection.Output, db2Command.Parameters["P1"].Direction);
            Assert.Equal(5, db2Command.Parameters["P2"].Size);
            Assert.Equal(ParameterDirection.ReturnValue, db2Command.Parameters["P3"].Direction);
        }

        [Fact]
        public void AddParam_With_Precision_And_Scale_Should_Set_Them()
        {
            using var db2Command = new DB2Command();
            // Called through the interface: exercises the extension method end to end.
            using IDb2Command command = new LnxDb2Command(db2Command);

            command.AddParam("AMOUNT", Db2Type.Decimal, 10, 2, 12.34m);

            var parameter = db2Command.Parameters["AMOUNT"];
            Assert.Equal(DB2Type.Decimal, parameter.DB2Type);
            Assert.Equal((byte)10, parameter.Precision);
            Assert.Equal((byte)2, parameter.Scale);
            Assert.Equal(12.34m, parameter.Value);
        }

        [Fact]
        public void CommandTimeout_Should_Be_Applied_To_Provider_Command()
        {
            using var db2Command = new DB2Command();
            using IDb2Command command = new LnxDb2Command(db2Command);

            command.SetCommandTimeout(120);

            Assert.Equal(120, db2Command.CommandTimeout);
            Assert.Equal(120, command.GetCommandTimeout());
        }

        [Fact]
        public void ReadParam_Should_Throw_When_Parameter_Does_Not_Exist()
        {
            using var command = new LnxDb2Command(new DB2Command());

            Assert.Throws<ArgumentException>(() => command.ReadParam("MISSING"));
        }

        [Fact]
        public void CreateDataAdapter_Should_Use_Command_As_SelectCommand()
        {
            using var db2Command = new DB2Command();
            using var command = new LnxDb2Command(db2Command);

            using var adapter = (DB2DataAdapter)command.CreateDataAdapter();

            Assert.Same(db2Command, adapter.SelectCommand);
        }

        [Fact]
        public void Command_Should_Throw_ObjectDisposedException_After_Dispose()
        {
            var command = new LnxDb2Command(new DB2Command());

            command.Dispose();
            command.Dispose(); // idempotent

            Assert.Throws<ObjectDisposedException>(() => command.AddParam("P1", 1));
            Assert.Throws<ObjectDisposedException>(() => command.AddParam("P1", LnxDb2Type.Integer, 1));
            Assert.Throws<ObjectDisposedException>(() => command.ReadParam("P1"));
            Assert.Throws<ObjectDisposedException>(() => command.CreateDataAdapter());
        }

        [Fact]
        public void Wrappers_Should_Reject_Null_Provider_Objects()
        {
            Assert.Throws<ArgumentNullException>(() => new LnxDb2Command(null!));
            Assert.Throws<ArgumentNullException>(() => new LnxDb2Transaction(null!));
        }

        // ---- Connection (Linux only: loads the native IBM CLI driver) ---------------------

        [LinuxOnlyFact]
        public void CreateCommand_Should_Set_Text_Type_And_Connection()
        {
            using var connection = new LnxDb2Connection(TestConnectionString);

            using var command = connection.CreateCommand("SELECT 1 FROM SYSIBM.SYSDUMMY1", CommandType.Text);

            Assert.NotNull(command);
            Assert.IsType<DB2Connection>(connection.GetDbConnection());
        }

        [LinuxOnlyFact]
        public void CreateCommand_With_Invalid_Transaction_Should_Throw()
        {
            using var connection = new LnxDb2Connection(TestConnectionString);
            var foreign = new Mock<IDb2Transaction>();
            foreign.SetupGet(t => t.Transaction).Returns(new Mock<IDbTransaction>().Object);

            Assert.Throws<ArgumentNullException>(() => connection.CreateCommand("Q", CommandType.Text, null!));
            Assert.Throws<ArgumentException>(() => connection.CreateCommand("Q", CommandType.Text, foreign.Object));
        }

        [LinuxOnlyFact]
        public async Task Connection_Should_Throw_ObjectDisposedException_After_Dispose()
        {
            var connection = new LnxDb2Connection(TestConnectionString);

            connection.Dispose();
            connection.Dispose(); // idempotent

            Assert.Throws<ObjectDisposedException>(() => connection.CreateCommand("Q", CommandType.Text));
            Assert.Throws<ObjectDisposedException>(() => connection.BeginTransaction());
            Assert.Throws<ObjectDisposedException>(() => connection.BeginTransaction(IsolationLevel.ReadCommitted));
            await Assert.ThrowsAsync<ObjectDisposedException>(() => connection.Open(TestContext.Current.CancellationToken));
        }
    }
}
