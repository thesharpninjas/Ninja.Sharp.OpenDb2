// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using OpenDb2.Interfaces;
using System.Data;
using System.Data.Common;

namespace OpenDb2.Drivers
{
    /// <summary>
    /// Provider-independent implementation of <see cref="IDb2Connection"/> shared by the Windows and Linux drivers.
    /// </summary>
    /// <typeparam name="TConnection">The ADO.NET connection type of the underlying provider.</typeparam>
    /// <typeparam name="TCommand">The ADO.NET command type of the underlying provider.</typeparam>
    /// <typeparam name="TTransaction">The ADO.NET transaction type of the underlying provider.</typeparam>
    /// <remarks>
    /// Derived classes wrap the provider objects returned by <see cref="CreateProviderCommand(string, CommandType)"/>
    /// and <see cref="BeginProviderTransaction()"/> in their platform-specific command and transaction types.
    /// </remarks>
    public abstract class Db2ConnectionBase<TConnection, TCommand, TTransaction> : IDb2Connection, IDb2ExtendedConnection
        where TConnection : DbConnection
        where TCommand : DbCommand
        where TTransaction : DbTransaction
    {
        /// <summary>
        /// Initializes a new instance wrapping the specified provider connection.
        /// </summary>
        /// <param name="connection">The underlying provider connection. It is disposed together with this instance.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="connection"/> is <see langword="null"/>.</exception>
        protected Db2ConnectionBase(TConnection connection)
        {
            ArgumentNullException.ThrowIfNull(connection);
            Connection = connection;
        }

        /// <summary>
        /// Gets the underlying provider connection.
        /// </summary>
        protected TConnection Connection { get; }

        /// <summary>
        /// Gets a value indicating whether this instance has been disposed.
        /// </summary>
        protected bool IsDisposed { get; private set; }

        /// <summary>
        /// Throws an <see cref="ObjectDisposedException"/> if this instance has been disposed.
        /// </summary>
        protected void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(IsDisposed, this);

        /// <inheritdoc />
        public async Task Open(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            // The scoped connection is shared by every service in the DI scope, so opening an
            // already open connection is a no-op instead of an error from the provider.
            switch (Connection.State)
            {
                case ConnectionState.Open:
                    return;
                case ConnectionState.Broken:
                    await Connection.CloseAsync().ConfigureAwait(false);
                    break;
            }

            await Connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task Close()
        {
            ThrowIfDisposed();
            await Connection.CloseAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Starts a provider transaction on <see cref="Connection"/>.
        /// </summary>
        /// <returns>The provider transaction.</returns>
        /// <exception cref="ObjectDisposedException">Thrown when this instance has been disposed.</exception>
        protected TTransaction BeginProviderTransaction()
        {
            ThrowIfDisposed();
            return (TTransaction)Connection.BeginTransaction();
        }

        /// <summary>
        /// Starts a provider transaction with the specified isolation level on <see cref="Connection"/>.
        /// </summary>
        /// <param name="isolationLevel">The isolation level of the transaction.</param>
        /// <returns>The provider transaction.</returns>
        /// <exception cref="ObjectDisposedException">Thrown when this instance has been disposed.</exception>
        protected TTransaction BeginProviderTransaction(IsolationLevel isolationLevel)
        {
            ThrowIfDisposed();
            return (TTransaction)Connection.BeginTransaction(isolationLevel);
        }

        /// <inheritdoc />
        /// <exception cref="ObjectDisposedException">Thrown when this instance has been disposed.</exception>
        public DbConnection DbConnection
        {
            get
            {
                ThrowIfDisposed();
                return Connection;
            }
        }

        /// <summary>
        /// Creates a provider command on <see cref="Connection"/>.
        /// </summary>
        /// <param name="commandText">The SQL text or stored procedure name.</param>
        /// <param name="commandType">How <paramref name="commandText"/> is interpreted.</param>
        /// <returns>The provider command.</returns>
        /// <exception cref="ObjectDisposedException">Thrown when this instance has been disposed.</exception>
        protected TCommand CreateProviderCommand(string commandText, CommandType commandType)
        {
            ThrowIfDisposed();

            var command = (TCommand)Connection.CreateCommand();
            command.CommandText = commandText;
            command.CommandType = commandType;

            return command;
        }

        /// <summary>
        /// Creates a provider command on <see cref="Connection"/> enlisted in the specified transaction.
        /// </summary>
        /// <param name="commandText">The SQL text or stored procedure name.</param>
        /// <param name="commandType">How <paramref name="commandText"/> is interpreted.</param>
        /// <param name="transaction">A transaction started on this connection.</param>
        /// <returns>The provider command.</returns>
        /// <exception cref="ObjectDisposedException">Thrown when this instance has been disposed.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="transaction"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="transaction"/> does not wrap a <typeparamref name="TTransaction"/>.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the transaction belongs to another connection or has already been committed or rolled back.</exception>
        protected TCommand CreateProviderCommand(string commandText, CommandType commandType, IDb2Transaction transaction)
        {
            ThrowIfDisposed();
            ArgumentNullException.ThrowIfNull(transaction);

            if (transaction.Transaction is not TTransaction providerTransaction)
                throw new ArgumentException($"Expected a transaction of type {typeof(TTransaction).Name} but got {transaction.Transaction?.GetType().Name ?? "null"}.", nameof(transaction));

            if (!ReferenceEquals(providerTransaction.Connection, Connection))
                throw new InvalidOperationException("The transaction is not associated with this connection, or it has already been committed or rolled back.");

            var command = CreateProviderCommand(commandText, commandType);
            command.Transaction = providerTransaction;

            return command;
        }

        /// <summary>
        /// Implements <see cref="IDb2Connection.BeginTransaction"/>.
        /// </summary>
        /// <returns>The platform-specific transaction wrapper.</returns>
        protected abstract IDb2Transaction BeginTransactionCore();

        /// <summary>
        /// Implements <see cref="IDb2ExtendedConnection.BeginTransaction(IsolationLevel)"/>.
        /// </summary>
        /// <param name="isolationLevel">The isolation level of the transaction.</param>
        /// <returns>The platform-specific transaction wrapper.</returns>
        /// <remarks>
        /// Virtual rather than abstract so that existing derived classes remain compatible;
        /// the default implementation throws <see cref="NotSupportedException"/>. Both built-in drivers override it.
        /// </remarks>
        /// <exception cref="NotSupportedException">Thrown by the default implementation.</exception>
        protected virtual IDb2Transaction BeginTransactionCore(IsolationLevel isolationLevel)
            => throw new NotSupportedException($"{GetType().Name} does not support transactions with an explicit isolation level.");

        /// <summary>
        /// Implements <see cref="IDb2Connection.CreateCommand(string, CommandType)"/>.
        /// </summary>
        /// <param name="commandText">The SQL text or stored procedure name.</param>
        /// <param name="commandType">How <paramref name="commandText"/> is interpreted.</param>
        /// <returns>The platform-specific command wrapper.</returns>
        protected abstract IDb2Command CreateCommandCore(string commandText, CommandType commandType);

        /// <summary>
        /// Implements <see cref="IDb2Connection.CreateCommand(string, CommandType, IDb2Transaction)"/>.
        /// </summary>
        /// <param name="commandText">The SQL text or stored procedure name.</param>
        /// <param name="commandType">How <paramref name="commandText"/> is interpreted.</param>
        /// <param name="transaction">A transaction started on this connection.</param>
        /// <returns>The platform-specific command wrapper.</returns>
        protected abstract IDb2Command CreateCommandCore(string commandText, CommandType commandType, IDb2Transaction transaction);

        /// <inheritdoc />
        IDb2Transaction IDb2Connection.BeginTransaction() => BeginTransactionCore();

        /// <inheritdoc />
        IDb2Transaction IDb2ExtendedConnection.BeginTransaction(IsolationLevel isolationLevel) => BeginTransactionCore(isolationLevel);

        /// <inheritdoc />
        IDb2Command IDb2Connection.CreateCommand(string commandText, CommandType commandType) => CreateCommandCore(commandText, commandType);

        /// <inheritdoc />
        IDb2Command IDb2Connection.CreateCommand(string commandText, CommandType commandType, IDb2Transaction transaction) => CreateCommandCore(commandText, commandType, transaction);

        /// <inheritdoc />
        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Releases the resources used by this instance. Disposing the provider connection also closes it.
        /// </summary>
        /// <param name="disposing"><see langword="true"/> when called from <see cref="Dispose()"/>; <see langword="false"/> when called from a finalizer.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (IsDisposed) return;
            IsDisposed = true;

            if (disposing)
                Connection.Dispose();
        }
    }
}
