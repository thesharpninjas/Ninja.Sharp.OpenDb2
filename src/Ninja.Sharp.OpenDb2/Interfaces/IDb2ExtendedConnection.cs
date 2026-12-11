// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using System.Data;
using System.Data.Common;

namespace OpenDb2.Interfaces
{
    /// <summary>
    /// Optional capabilities of an <see cref="IDb2Connection"/>: transactions with an explicit isolation level
    /// and access to the underlying ADO.NET connection.
    /// </summary>
    /// <remarks>
    /// Kept separate from <see cref="IDb2Connection"/> so that existing implementations of that interface
    /// remain compatible. Callers normally use the extension methods in <see cref="Db2ConnectionExtensions"/>
    /// (<c>BeginTransaction(IsolationLevel)</c>, <c>GetDbConnection</c>).
    /// Both built-in drivers implement this interface.
    /// </remarks>
    public interface IDb2ExtendedConnection
    {
        /// <summary>
        /// Gets the underlying ADO.NET connection (<c>OleDbConnection</c> on Windows, <c>DB2Connection</c> on Linux),
        /// for example to use it with Dapper. Its lifetime is managed by the <see cref="IDb2Connection"/>: do not dispose it.
        /// </summary>
        DbConnection DbConnection { get; }

        /// <summary>
        /// Begins a new transaction with the specified isolation level. The connection must be open.
        /// </summary>
        /// <param name="isolationLevel">The isolation level of the transaction.</param>
        /// <returns>The new transaction.</returns>
        /// <exception cref="ObjectDisposedException">Thrown when the connection has been disposed.</exception>
        IDb2Transaction BeginTransaction(IsolationLevel isolationLevel);
    }
}
