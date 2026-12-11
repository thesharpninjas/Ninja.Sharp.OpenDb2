// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using System.Data;

namespace OpenDb2.Interfaces
{
    /// <summary>
    /// Represents a DB2 database transaction.
    /// </summary>
    /// <remarks>
    /// Disposing a transaction that was neither committed nor rolled back rolls it back.
    /// </remarks>
    public interface IDb2Transaction : IDisposable
    {
        /// <summary>
        /// Commits the current transaction, making all changes permanent.
        /// </summary>
        /// <exception cref="ObjectDisposedException">Thrown when the transaction has been disposed.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the transaction has already been committed or rolled back.</exception>
        void Commit();

        /// <summary>
        /// Rolls back the current transaction, undoing all changes.
        /// </summary>
        /// <exception cref="ObjectDisposedException">Thrown when the transaction has been disposed.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the transaction has already been committed or rolled back.</exception>
        void Rollback();

        /// <summary>
        /// Gets the underlying provider transaction object.
        /// </summary>
        IDbTransaction Transaction { get; }
    }
}
