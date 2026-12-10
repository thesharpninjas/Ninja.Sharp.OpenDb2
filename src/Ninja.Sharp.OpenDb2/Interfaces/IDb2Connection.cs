// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using System.Data;

namespace OpenDb2.Interfaces
{
    /// <summary>
    /// Represents a connection to a DB2 database.
    /// </summary>
    /// <remarks>
    /// When resolved from dependency injection the instance is scoped and owned by the container:
    /// do not dispose it yourself.
    /// <para>
    /// The underlying drivers (System.Data.OleDb and IBM.Data.Db2) do not provide truly asynchronous I/O:
    /// the <see cref="Task"/>-returning methods complete synchronously on the calling thread.
    /// </para>
    /// </remarks>
    public interface IDb2Connection : IDisposable
    {
        /// <summary>
        /// Opens the DB2 database connection.
        /// </summary>
        /// <remarks>
        /// Calling this method on a connection that is already open does nothing, so every service sharing
        /// the scoped connection can call it safely. A broken connection is closed and opened again.
        /// </remarks>
        /// <param name="cancellationToken">A token to cancel the operation.</param>
        /// <returns>A task representing the operation.</returns>
        /// <exception cref="ObjectDisposedException">Thrown when the connection has been disposed.</exception>
        Task Open(CancellationToken cancellationToken = default);

        /// <summary>
        /// Closes the DB2 database connection.
        /// </summary>
        /// <returns>A task representing the operation.</returns>
        /// <exception cref="ObjectDisposedException">Thrown when the connection has been disposed.</exception>
        Task Close();

        /// <summary>
        /// Begins a new transaction on the DB2 connection. The connection must be open.
        /// </summary>
        /// <returns>An instance of <see cref="IDb2Transaction"/> representing the new transaction.</returns>
        /// <exception cref="ObjectDisposedException">Thrown when the connection has been disposed.</exception>
        IDb2Transaction BeginTransaction();

        /// <summary>
        /// Creates a new command to be executed against the DB2 database.
        /// </summary>
        /// <param name="commandText">
        /// The SQL text or stored procedure to execute. Never build it by concatenating user input:
        /// pass values as parameters with <c>AddParam</c> to prevent SQL injection.
        /// </param>
        /// <param name="commandType">The type of command (e.g., Text, StoredProcedure).</param>
        /// <returns>An instance of <see cref="IDb2Command"/> representing the new command. Dispose it when done.</returns>
        /// <exception cref="ObjectDisposedException">Thrown when the connection has been disposed.</exception>
        IDb2Command CreateCommand(string commandText, CommandType commandType);

        /// <summary>
        /// Creates a new command to be executed against the DB2 database within the context of a transaction.
        /// </summary>
        /// <param name="commandText">
        /// The SQL text or stored procedure to execute. Never build it by concatenating user input:
        /// pass values as parameters with <c>AddParam</c> to prevent SQL injection.
        /// </param>
        /// <param name="commandType">The type of command (e.g., Text, StoredProcedure).</param>
        /// <param name="transaction">A transaction started on this connection with <see cref="BeginTransaction"/>.</param>
        /// <returns>An instance of <see cref="IDb2Command"/> representing the new command. Dispose it when done.</returns>
        /// <exception cref="ObjectDisposedException">Thrown when the connection has been disposed.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="transaction"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="transaction"/> was created by a different driver.</exception>
        /// <exception cref="InvalidOperationException">Thrown when <paramref name="transaction"/> belongs to another connection or has already been committed or rolled back.</exception>
        IDb2Command CreateCommand(string commandText, CommandType commandType, IDb2Transaction transaction);
    }
}
