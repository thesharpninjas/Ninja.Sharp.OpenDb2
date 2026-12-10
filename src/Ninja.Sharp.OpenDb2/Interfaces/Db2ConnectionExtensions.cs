// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using System.Data;
using System.Data.Common;

namespace OpenDb2.Interfaces
{
    /// <summary>
    /// Extension methods for <see cref="IDb2Connection"/>.
    /// </summary>
    public static class Db2ConnectionExtensions
    {
        /// <summary>
        /// Begins a new transaction with the specified isolation level. The connection must be open.
        /// </summary>
        /// <param name="connection">The connection to start the transaction on.</param>
        /// <param name="isolationLevel">The isolation level of the transaction.</param>
        /// <returns>The new transaction.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="connection"/> is <see langword="null"/>.</exception>
        /// <exception cref="NotSupportedException">Thrown when the connection does not implement <see cref="IDb2ExtendedConnection"/>.</exception>
        /// <exception cref="ObjectDisposedException">Thrown when the connection has been disposed.</exception>
        public static IDb2Transaction BeginTransaction(this IDb2Connection connection, IsolationLevel isolationLevel)
            => GetCapability(connection, "transactions with an explicit isolation level").BeginTransaction(isolationLevel);

        /// <summary>
        /// Gets the underlying ADO.NET connection (<c>OleDbConnection</c> on Windows, <c>DB2Connection</c> on Linux),
        /// for example to use it with Dapper.
        /// </summary>
        /// <param name="connection">The connection to unwrap.</param>
        /// <returns>The underlying connection. Its lifetime is managed by <paramref name="connection"/>: do not dispose it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="connection"/> is <see langword="null"/>.</exception>
        /// <exception cref="NotSupportedException">Thrown when the connection does not implement <see cref="IDb2ExtendedConnection"/>.</exception>
        public static DbConnection GetDbConnection(this IDb2Connection connection)
            => GetCapability(connection, "access to the underlying connection").DbConnection;

        private static IDb2ExtendedConnection GetCapability(IDb2Connection connection, string feature)
        {
            ArgumentNullException.ThrowIfNull(connection);

            return connection as IDb2ExtendedConnection
                ?? throw new NotSupportedException($"{connection.GetType().Name} does not support {feature} (it does not implement {nameof(IDb2ExtendedConnection)}).");
        }
    }
}
