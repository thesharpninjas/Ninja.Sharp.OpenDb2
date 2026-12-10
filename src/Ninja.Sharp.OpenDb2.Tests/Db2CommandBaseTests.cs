// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using Ninja.Sharp.OpenDb2.Tests.Fakes;
using OpenDb2.Enums;
using OpenDb2.Interfaces;
using System.Data;

namespace Ninja.Sharp.OpenDb2.Tests
{
    /// <summary>
    /// Tests the provider-independent command logic with an in-memory fake provider (no database, any OS).
    /// </summary>
    public class Db2CommandBaseTests
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private static (FakeDbCommand Provider, IDb2Command Command) Create(object? scalarResult = null)
        {
            var provider = new FakeDbCommand { ScalarResult = scalarResult, NonQueryResult = 3 };
            return (provider, new FakeDb2Command(provider));
        }

        // ---- Execution -------------------------------------------------------------------

        [Fact]
        public async Task ExecuteNonQuery_Should_Return_Affected_Rows()
        {
            var (_, command) = Create();
            using (command)
            {
                Assert.Equal(3, await command.ExecuteNonQuery(Ct));
            }
        }

        [Fact]
        public async Task ExecuteReader_Should_Return_Provider_Reader()
        {
            var (_, command) = Create(scalarResult: 42);
            using (command)
            {
                await using var reader = await command.ExecuteReader(Ct);

                Assert.True(await reader.ReadAsync(Ct));
                Assert.Equal(42, reader.GetValue(0));
            }
        }

        [Fact]
        public async Task ExecuteScalar_Should_Return_Raw_Value()
        {
            var (_, command) = Create(scalarResult: 42L);
            using (command)
            {
                Assert.Equal(42L, await command.ExecuteScalar(Ct));
            }
        }

        [Fact]
        public async Task ExecuteScalar_Of_T_Should_Return_Value_Of_Same_Type()
        {
            var (_, command) = Create(scalarResult: "ABC");
            using (command)
            {
                Assert.Equal("ABC", await command.ExecuteScalar<string>(Ct));
            }
        }

        [Fact]
        public async Task ExecuteScalar_Of_T_Should_Convert_Numeric_Types()
        {
            var (_, command) = Create(scalarResult: 42L); // e.g. DB2 BIGINT / COUNT(*)
            using (command)
            {
                Assert.Equal(42, await command.ExecuteScalar<int>(Ct));
                Assert.Equal(42, await command.ExecuteScalar<int?>(Ct));
                Assert.Equal(42m, await command.ExecuteScalar<decimal>(Ct));
            }
        }

        [Fact]
        public async Task ExecuteScalar_Of_T_Should_Use_Invariant_Culture()
        {
            var (_, command) = Create(scalarResult: "1.5");
            using (command)
            {
                Assert.Equal(1.5m, await command.ExecuteScalar<decimal>(Ct));
            }
        }

        [Fact]
        public async Task ExecuteScalar_Of_T_Should_Convert_To_Enum()
        {
            var (_, command) = Create(scalarResult: 1);
            using (command)
            {
                Assert.Equal(ConnectionState.Open, await command.ExecuteScalar<ConnectionState>(Ct));
            }
        }

        [Fact]
        public async Task ExecuteScalar_Of_T_Should_Convert_Db2_Date_And_Time_To_DateOnly_And_TimeOnly()
        {
            var (provider, command) = Create(scalarResult: new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Unspecified));
            using (command)
            {
                Assert.Equal(new DateOnly(2026, 12, 10), await command.ExecuteScalar<DateOnly>(Ct));
                Assert.Equal(new DateOnly(2026, 12, 10), await command.ExecuteScalar<DateOnly?>(Ct));

                provider.ScalarResult = new TimeSpan(13, 45, 30);
                Assert.Equal(new TimeOnly(13, 45, 30), await command.ExecuteScalar<TimeOnly>(Ct));

                provider.ScalarResult = new DateTime(2026, 12, 10, 8, 15, 0, DateTimeKind.Unspecified);
                Assert.Equal(new TimeOnly(8, 15), await command.ExecuteScalar<TimeOnly?>(Ct));

                provider.ScalarResult = DBNull.Value;
                Assert.Null(await command.ExecuteScalar<DateOnly?>(Ct));
            }
        }

        [Fact]
        public async Task ExecuteScalar_Of_T_Should_Return_Default_For_Null_DBNull_Or_Empty_Result()
        {
            var (provider, command) = Create(scalarResult: DBNull.Value);
            using (command)
            {
                Assert.Null(await command.ExecuteScalar<int?>(Ct));
                Assert.Equal(0, await command.ExecuteScalar<int>(Ct));
                Assert.Null(await command.ExecuteScalar<string>(Ct));

                provider.ScalarResult = null; // empty result set
                Assert.Null(await command.ExecuteScalar<int?>(Ct));
            }
        }

        [Fact]
        public async Task ExecuteScalar_Of_T_Should_Throw_When_Value_Cannot_Be_Converted()
        {
            var (_, command) = Create(scalarResult: "not a number");
            using (command)
            {
                await Assert.ThrowsAsync<FormatException>(() => command.ExecuteScalar<int>(Ct));
            }
        }

        // ---- Command timeout -------------------------------------------------------------

        [Fact]
        public void CommandTimeout_Should_Be_Read_And_Written_On_The_Provider_Command()
        {
            var (provider, command) = Create();
            using (command)
            {
                Assert.Equal(30, command.GetCommandTimeout());

                command.SetCommandTimeout(120);

                Assert.Equal(120, provider.CommandTimeout);
                Assert.Equal(120, command.GetCommandTimeout());

                command.SetCommandTimeout(0); // no limit
                Assert.Equal(0, provider.CommandTimeout);
            }
        }

        [Fact]
        public void CommandTimeout_Should_Reject_Negative_Values()
        {
            var (provider, command) = Create();
            using (command)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => command.SetCommandTimeout(-1));
                Assert.Throws<ArgumentOutOfRangeException>(() => ((IDb2ExtendedCommand)command).CommandTimeout = -1);
                Assert.Equal(30, provider.CommandTimeout);
            }
        }

        // ---- Parameters ------------------------------------------------------------------

        [Fact]
        public void AddParam_Overloads_Should_Configure_Parameters()
        {
            var (provider, command) = Create();
            using (command)
            {
                command.AddParam("P1", 1);
                command.AddParam("P2", Db2Type.VarChar, null);
                command.AddParam("P3", Db2Type.Char, 5, "ABCDE");
                command.AddParam("P4", Db2Type.VarChar, 100, ParameterDirection.Output);
                command.AddParam("P5", Db2Type.Decimal, 10, 2, 1.25m);

                var p = provider.Parameters;
                Assert.Equal(1, p["P1"].Value);
                Assert.Equal(DBNull.Value, p["P2"].Value);
                Assert.Equal(5, p["P3"].Size);
                Assert.Equal(ParameterDirection.Output, p["P4"].Direction);
                Assert.Equal((byte)10, p["P5"].Precision);
                Assert.Equal((byte)2, p["P5"].Scale);
                Assert.Equal(Db2Type.Decimal, ((FakeDbParameter)p["P5"]).Db2Type);
            }
        }

        [Fact]
        public void ReadParam_Should_Validate_The_Name()
        {
            var (_, command) = Create();
            using (command)
            {
                command.AddParam("P1", "x");

                Assert.Equal("x", command.ReadParam("P1"));
                Assert.Throws<ArgumentException>(() => command.ReadParam("MISSING"));
                Assert.ThrowsAny<ArgumentException>(() => command.ReadParam(" "));
            }
        }

        // ---- Dispose ---------------------------------------------------------------------

        [Fact]
        public async Task Members_Should_Throw_After_Dispose_And_Dispose_Provider_Command()
        {
            var (provider, command) = Create();

            command.Dispose();
            command.Dispose(); // idempotent

            Assert.True(provider.IsDisposed);
            Assert.Throws<ObjectDisposedException>(() => command.AddParam("P", 1));
            Assert.Throws<ObjectDisposedException>(() => command.ReadParam("P"));
            Assert.Throws<ObjectDisposedException>(() => command.GetCommandTimeout());
            Assert.Throws<ObjectDisposedException>(() => command.SetCommandTimeout(10));
            await Assert.ThrowsAsync<ObjectDisposedException>(() => command.ExecuteNonQuery(Ct));
            await Assert.ThrowsAsync<ObjectDisposedException>(() => command.ExecuteReader(Ct));
            await Assert.ThrowsAsync<ObjectDisposedException>(() => command.ExecuteScalar(Ct));
        }
    }
}
