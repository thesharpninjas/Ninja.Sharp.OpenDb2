// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using IBM.Data.Db2;
using OpenDb2.Interfaces;
using OpenDb2.Interfaces.Linux;
using System.Data;

namespace OpenDb2.Drivers.Linux
{
    /// <summary>
    /// Linux DB2 connection implementation backed by <see cref="DB2Connection"/> (IBM.Data.Db2).
    /// Registered as a scoped service via <c>AddLnxDb2Services</c> or <c>AddDb2Services</c> on Linux.
    /// </summary>
    /// <param name="connectionString">The IBM DB2 connection string used to connect to the DB2 instance.</param>
    public class LnxDb2Connection(string connectionString)
        : Db2ConnectionBase<DB2Connection, DB2Command, DB2Transaction>(new DB2Connection(connectionString)), ILnxDb2Connection
    {
        /// <inheritdoc />
        public ILnxDb2Transaction BeginTransaction()
            => new LnxDb2Transaction(BeginProviderTransaction());

        /// <inheritdoc />
        public ILnxDb2Command CreateCommand(string commandText, CommandType commandType)
            => new LnxDb2Command(CreateProviderCommand(commandText, commandType));

        /// <inheritdoc />
        public ILnxDb2Command CreateCommand(string commandText, CommandType commandType, IDb2Transaction transaction)
            => new LnxDb2Command(CreateProviderCommand(commandText, commandType, transaction));

        /// <inheritdoc />
        /// <summary>
        /// Begins a new transaction with the specified isolation level. The connection must be open.
        /// </summary>
        /// <param name="isolationLevel">The isolation level of the transaction.</param>
        /// <returns>The new transaction.</returns>
        /// <exception cref="ObjectDisposedException">Thrown when the connection has been disposed.</exception>
        public ILnxDb2Transaction BeginTransaction(IsolationLevel isolationLevel)
            => new LnxDb2Transaction(BeginProviderTransaction(isolationLevel));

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
