// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using OpenDb2.Interfaces;
using OpenDb2.Interfaces.Windows;
using System.Data;
using System.Data.OleDb;
using System.Runtime.Versioning;

namespace OpenDb2.Drivers.Windows
{
    /// <summary>
    /// Windows-specific DB2 connection implementation backed by <see cref="OleDbConnection"/>.
    /// Registered as a scoped service via <c>AddWinDb2Services</c> or <c>AddDb2Services</c> on Windows.
    /// </summary>
    /// <param name="connectionString">The OleDb connection string used to connect to the DB2 instance.</param>
    [SupportedOSPlatform("windows")]
    public class WinDb2Connection(string connectionString)
        : Db2ConnectionBase<OleDbConnection, OleDbCommand, OleDbTransaction>(new OleDbConnection(connectionString)), IWinDb2Connection
    {
        /// <inheritdoc />
        public IWinDb2Transaction BeginTransaction()
            => new WinDb2Transaction(BeginProviderTransaction());

        /// <inheritdoc />
        public IWinDb2Command CreateCommand(string commandText, CommandType commandType)
            => new WinDb2Command(CreateProviderCommand(commandText, commandType));

        /// <inheritdoc />
        public IWinDb2Command CreateCommand(string commandText, CommandType commandType, IDb2Transaction transaction)
            => new WinDb2Command(CreateProviderCommand(commandText, commandType, transaction));

        /// <inheritdoc />
        /// <summary>
        /// Begins a new transaction with the specified isolation level. The connection must be open.
        /// </summary>
        /// <param name="isolationLevel">The isolation level of the transaction.</param>
        /// <returns>The new transaction.</returns>
        /// <exception cref="ObjectDisposedException">Thrown when the connection has been disposed.</exception>
        public IWinDb2Transaction BeginTransaction(IsolationLevel isolationLevel)
            => new WinDb2Transaction(BeginProviderTransaction(isolationLevel));

        /// <inheritdoc />
        protected override IDb2Transaction BeginTransactionCore() => BeginTransaction();

        /// <inheritdoc />
        protected override IDb2Transaction BeginTransactionCore(IsolationLevel isolationLevel) => BeginTransaction(isolationLevel);

        /// <inheritdoc />
        protected override IDb2Command CreateCommandCore(string commandText, CommandType commandType)
            => CreateCommand(commandText, commandType);

        /// <inheritdoc />
        protected override IDb2Command CreateCommandCore(string commandText, CommandType commandType, IDb2Transaction transaction)
            => CreateCommand(commandText, commandType, transaction);
    }
}
