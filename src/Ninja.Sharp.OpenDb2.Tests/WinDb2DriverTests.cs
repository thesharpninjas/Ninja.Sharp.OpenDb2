// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using Moq;
using Ninja.Sharp.OpenDb2.Tests.Attribute;
using OpenDb2.Drivers.Windows;
using OpenDb2.Enums;
using OpenDb2.Interfaces;
using System.Data;
using System.Data.OleDb;
using System.Runtime.Versioning;

namespace Ninja.Sharp.OpenDb2.Tests
{
    /// <summary>
    /// Tests for the Windows (OleDb) driver wrappers that do not require a live DB2 instance.
    /// </summary>
    [SupportedOSPlatform("windows")]
    public class WinDb2DriverTests
    {
        private const string TestConnectionString = "Provider=IBMDADB2;Database=TESTDB;Hostname=localhost;Port=50000;";

        // ---- Command ---------------------------------------------------------------------

        [WindowsOnlyFact]
        public void AddParam_With_Null_Value_Should_Store_DBNull()
        {
            using var oleDbCommand = new OleDbCommand();
            using var command = new WinDb2Command(oleDbCommand);

            command.AddParam("P1", null);
            command.AddParam("P2", Db2Type.VarChar, null);
            command.AddParam("P3", Db2Type.VarChar, 10, null);

            Assert.Equal(DBNull.Value, command.ReadParam("P1"));
            Assert.Equal(DBNull.Value, command.ReadParam("P2"));
            Assert.Equal(DBNull.Value, command.ReadParam("P3"));
        }

        [WindowsOnlyFact]
        public void AddParam_With_Db2Type_Should_Map_To_OleDbType()
        {
            using var oleDbCommand = new OleDbCommand();
            using var command = new WinDb2Command(oleDbCommand);

            command.AddParam("P1", Db2Type.Timestamp, DateTime.UnixEpoch);
            command.AddParam("P2", Db2Type.VarChar, 250, ParameterDirection.Output);

            Assert.Equal(OleDbType.DBTimeStamp, oleDbCommand.Parameters["P1"].OleDbType);
            Assert.Equal(OleDbType.VarChar, oleDbCommand.Parameters["P2"].OleDbType);
            Assert.Equal(250, oleDbCommand.Parameters["P2"].Size);
            Assert.Equal(ParameterDirection.Output, oleDbCommand.Parameters["P2"].Direction);
        }

        [WindowsOnlyFact]
        public void AddParam_With_Precision_And_Scale_Should_Set_Them()
        {
            using var oleDbCommand = new OleDbCommand();
            // Called through the interface: exercises the extension method end to end.
            using IDb2Command command = new WinDb2Command(oleDbCommand);

            command.AddParam("AMOUNT", Db2Type.Decimal, 10, 2, 12.34m);

            var parameter = oleDbCommand.Parameters["AMOUNT"];
            Assert.Equal(OleDbType.Decimal, parameter.OleDbType);
            Assert.Equal((byte)10, parameter.Precision);
            Assert.Equal((byte)2, parameter.Scale);
            Assert.Equal(12.34m, parameter.Value);
        }

        [WindowsOnlyFact]
        public void ReadParam_Should_Throw_When_Parameter_Does_Not_Exist()
        {
            using var command = new WinDb2Command(new OleDbCommand());

            Assert.Throws<ArgumentException>(() => command.ReadParam("MISSING"));
        }

        [WindowsOnlyFact]
        public void Command_Should_Throw_ObjectDisposedException_After_Dispose()
        {
            var command = new WinDb2Command(new OleDbCommand());

            command.Dispose();
            command.Dispose(); // idempotent

            Assert.Throws<ObjectDisposedException>(() => command.AddParam("P1", 1));
            Assert.Throws<ObjectDisposedException>(() => command.ReadParam("P1"));
            Assert.Throws<ObjectDisposedException>(() => command.CreateDataAdapter());
        }

        [WindowsOnlyFact]
        public void Command_Dispose_Should_Dispose_Underlying_Provider_Command()
        {
            var oleDbCommand = new OleDbCommand();
            var disposed = false;
            oleDbCommand.Disposed += (_, _) => disposed = true;

            new WinDb2Command(oleDbCommand).Dispose();

            Assert.True(disposed);
        }

        [WindowsOnlyFact]
        public void Wrappers_Should_Reject_Null_Provider_Objects()
        {
            Assert.Throws<ArgumentNullException>(() => new WinDb2Command(null!));
            Assert.Throws<ArgumentNullException>(() => new WinDb2Transaction(null!));
        }

        [WindowsOnlyFact]
        public void AddParam_With_Platform_Type_Should_Set_OleDbType_Size_And_Direction()
        {
            using var oleDbCommand = new OleDbCommand();
            using var command = new WinDb2Command(oleDbCommand);

            command.AddParam("P1", WinDb2Type.VarWChar, "x");
            command.AddParam("P2", WinDb2Type.Char, 5, "abcde");
            command.AddParam("P3", WinDb2Type.Integer, 4, ParameterDirection.ReturnValue);

            Assert.Equal(OleDbType.VarWChar, oleDbCommand.Parameters["P1"].OleDbType);
            Assert.Equal(5, oleDbCommand.Parameters["P2"].Size);
            Assert.Equal(ParameterDirection.ReturnValue, oleDbCommand.Parameters["P3"].Direction);
        }

        [WindowsOnlyFact]
        public void CreateDataAdapter_Should_Use_Command_As_SelectCommand()
        {
            using var oleDbCommand = new OleDbCommand();
            using var command = new WinDb2Command(oleDbCommand);

            using var adapter = (OleDbDataAdapter)command.CreateDataAdapter();

            Assert.Same(oleDbCommand, adapter.SelectCommand);
        }

        // ---- Connection ------------------------------------------------------------------

        [WindowsOnlyFact]
        public void CreateCommand_Should_Set_Text_And_Type()
        {
            using var connection = new WinDb2Connection(TestConnectionString);

            using var command = connection.CreateCommand("SELECT 1 FROM SYSIBM.SYSDUMMY1", CommandType.Text);

            Assert.NotNull(command);
        }

        [WindowsOnlyFact]
        public void CreateCommand_With_Null_Transaction_Should_Throw_ArgumentNullException()
        {
            using var connection = new WinDb2Connection(TestConnectionString);

            Assert.Throws<ArgumentNullException>(() =>
                connection.CreateCommand("QUERY", CommandType.Text, null!));
        }

        [WindowsOnlyFact]
        public void CreateCommand_With_Foreign_Transaction_Type_Should_Throw_ArgumentException()
        {
            using var connection = new WinDb2Connection(TestConnectionString);
            var transaction = new Mock<IDb2Transaction>();
            transaction.SetupGet(t => t.Transaction).Returns(new Mock<IDbTransaction>().Object);

            Assert.Throws<ArgumentException>(() =>
                connection.CreateCommand("QUERY", CommandType.Text, transaction.Object));
        }

        [WindowsOnlyFact]
        public async Task Connection_Should_Throw_ObjectDisposedException_After_Dispose()
        {
            var connection = new WinDb2Connection(TestConnectionString);

            connection.Dispose();
            connection.Dispose(); // idempotent

            Assert.Throws<ObjectDisposedException>(() => connection.CreateCommand("QUERY", CommandType.Text));
            Assert.Throws<ObjectDisposedException>(() => connection.BeginTransaction());
            Assert.Throws<ObjectDisposedException>(() => connection.BeginTransaction(IsolationLevel.ReadCommitted));
            await Assert.ThrowsAsync<ObjectDisposedException>(() => connection.Open(TestContext.Current.CancellationToken));
        }

        // ---- 1.4.0 capabilities ----------------------------------------------------------

        [WindowsOnlyFact]
        public void CommandTimeout_Should_Be_Applied_To_Provider_Command()
        {
            using var oleDbCommand = new OleDbCommand();
            using IDb2Command command = new WinDb2Command(oleDbCommand);

            command.SetCommandTimeout(120);

            Assert.Equal(120, oleDbCommand.CommandTimeout);
            Assert.Equal(120, command.GetCommandTimeout());
        }

        [WindowsOnlyFact]
        public void GetDbConnection_Should_Return_The_OleDbConnection()
        {
            using IDb2Connection connection = new WinDb2Connection(TestConnectionString);

            var dbConnection = Assert.IsType<OleDbConnection>(connection.GetDbConnection());
            Assert.Equal(TestConnectionString, dbConnection.ConnectionString);
        }

        [WindowsOnlyFact]
        public void AddParam_With_Graphic_Types_Should_Map_To_Unicode_OleDbTypes()
        {
            using var oleDbCommand = new OleDbCommand();
            using var command = new WinDb2Command(oleDbCommand);

            command.AddParam("P1", Db2Type.Graphic, "x");
            command.AddParam("P2", Db2Type.VarGraphic, "x");
            command.AddParam("P3", Db2Type.DbClob, "x");

            Assert.Equal(OleDbType.WChar, oleDbCommand.Parameters["P1"].OleDbType);
            Assert.Equal(OleDbType.VarWChar, oleDbCommand.Parameters["P2"].OleDbType);
            Assert.Equal(OleDbType.LongVarWChar, oleDbCommand.Parameters["P3"].OleDbType);
        }
    }
}
