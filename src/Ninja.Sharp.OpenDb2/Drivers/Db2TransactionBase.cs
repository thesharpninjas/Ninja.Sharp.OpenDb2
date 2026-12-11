// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using OpenDb2.Interfaces;
using System.Data;
using System.Data.Common;

namespace OpenDb2.Drivers
{
    /// <summary>
    /// Provider-independent implementation of <see cref="IDb2Transaction"/> shared by the Windows and Linux drivers.
    /// </summary>
    /// <typeparam name="TTransaction">The ADO.NET transaction type of the underlying provider.</typeparam>
    public abstract class Db2TransactionBase<TTransaction> : IDb2Transaction
        where TTransaction : DbTransaction
    {
        /// <summary>
        /// Initializes a new instance wrapping the specified provider transaction.
        /// </summary>
        /// <param name="transaction">The underlying provider transaction. It is disposed together with this instance.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="transaction"/> is <see langword="null"/>.</exception>
        protected Db2TransactionBase(TTransaction transaction)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            ProviderTransaction = transaction;
        }

        /// <summary>
        /// Gets the underlying provider transaction.
        /// </summary>
        protected TTransaction ProviderTransaction { get; }

        /// <summary>
        /// Gets a value indicating whether this instance has been disposed.
        /// </summary>
        protected bool IsDisposed { get; private set; }

        /// <inheritdoc />
        public IDbTransaction Transaction => ProviderTransaction;

        /// <inheritdoc />
        public void Commit()
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            ProviderTransaction.Commit();
        }

        /// <inheritdoc />
        public void Rollback()
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            ProviderTransaction.Rollback();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Releases the resources used by this instance. Disposing an uncommitted provider transaction rolls it back.
        /// </summary>
        /// <param name="disposing"><see langword="true"/> when called from <see cref="Dispose()"/>; <see langword="false"/> when called from a finalizer.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (IsDisposed) return;
            IsDisposed = true;

            if (disposing)
                ProviderTransaction.Dispose();
        }
    }
}
