// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using OpenDb2.Enums;
using OpenDb2.Interfaces;
using System.Data;
using System.Data.Common;

namespace OpenDb2.Drivers
{
    /// <summary>
    /// Provider-independent implementation of <see cref="IDb2Command"/> shared by the Windows and Linux drivers.
    /// </summary>
    /// <typeparam name="TCommand">The ADO.NET command type of the underlying provider.</typeparam>
    /// <remarks>
    /// Derived classes only supply what depends on the provider: how a typed parameter is created,
    /// how precision and scale are applied, and which data adapter to use.
    /// </remarks>
    public abstract class Db2CommandBase<TCommand> : IDb2Command, IDb2PrecisionCommand, IDb2ExtendedCommand
        where TCommand : DbCommand
    {
        /// <summary>
        /// Initializes a new instance wrapping the specified provider command.
        /// </summary>
        /// <param name="command">The underlying provider command. It is disposed together with this instance.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="command"/> is <see langword="null"/>.</exception>
        protected Db2CommandBase(TCommand command)
        {
            ArgumentNullException.ThrowIfNull(command);
            Command = command;
        }

        /// <summary>
        /// Gets the underlying provider command.
        /// </summary>
        protected TCommand Command { get; }

        /// <summary>
        /// Gets a value indicating whether this instance has been disposed.
        /// </summary>
        protected bool IsDisposed { get; private set; }

        /// <summary>
        /// Throws an <see cref="ObjectDisposedException"/> if this instance has been disposed.
        /// </summary>
        protected void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(IsDisposed, this);

        /// <inheritdoc />
        public void AddParam(string parameterName, object? value)
        {
            ThrowIfDisposed();
            var parameter = Command.CreateParameter();
            parameter.ParameterName = parameterName;
            parameter.Value = value ?? DBNull.Value;
            Command.Parameters.Add(parameter);
        }

        /// <inheritdoc />
        public void AddParam(string parameterName, Db2Type type, object? value)
        {
            ThrowIfDisposed();
            AddTypedParameter(parameterName, type).Value = value ?? DBNull.Value;
        }

        /// <inheritdoc />
        public void AddParam(string parameterName, Db2Type type, int size, object? value)
        {
            ThrowIfDisposed();
            var parameter = AddTypedParameter(parameterName, type);
            parameter.Size = size;
            parameter.Value = value ?? DBNull.Value;
        }

        /// <inheritdoc />
        public void AddParam(string parameterName, Db2Type type, int size, ParameterDirection direction)
        {
            ThrowIfDisposed();
            var parameter = AddTypedParameter(parameterName, type);
            parameter.Size = size;
            parameter.Direction = direction;
        }

        /// <inheritdoc />
        public void AddParam(string parameterName, Db2Type type, byte precision, byte scale, object? value)
        {
            ThrowIfDisposed();
            var parameter = AddTypedParameter(parameterName, type);
            SetPrecisionAndScale(parameter, precision, scale);
            parameter.Value = value ?? DBNull.Value;
        }

        /// <inheritdoc />
        public object? ReadParam(string parameterName)
        {
            ThrowIfDisposed();
            ArgumentException.ThrowIfNullOrWhiteSpace(parameterName);

            if (!Command.Parameters.Contains(parameterName))
                throw new ArgumentException($"Parameter '{parameterName}' not found.", nameof(parameterName));

            return Command.Parameters[parameterName].Value;
        }

        /// <inheritdoc />
        public Task<int> ExecuteNonQuery(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            return Command.ExecuteNonQueryAsync(cancellationToken);
        }

        /// <inheritdoc />
        public Task<DbDataReader> ExecuteReader(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            return Command.ExecuteReaderAsync(cancellationToken);
        }

        /// <inheritdoc />
        /// <exception cref="ObjectDisposedException">Thrown when this instance has been disposed.</exception>
        public Task<object?> ExecuteScalar(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            return Command.ExecuteScalarAsync(cancellationToken);
        }

        /// <inheritdoc />
        /// <exception cref="ObjectDisposedException">Thrown when this instance has been disposed.</exception>
        public int CommandTimeout
        {
            get
            {
                ThrowIfDisposed();
                return Command.CommandTimeout;
            }
            set
            {
                ThrowIfDisposed();
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                Command.CommandTimeout = value;
            }
        }

        /// <inheritdoc />
        public abstract DbDataAdapter CreateDataAdapter();

        /// <summary>
        /// Creates a parameter of the provider type that corresponds to <paramref name="type"/>
        /// and adds it to <see cref="Command"/>.
        /// </summary>
        /// <param name="parameterName">The name of the parameter.</param>
        /// <param name="type">The platform-agnostic data type.</param>
        /// <returns>The parameter that was added.</returns>
        protected abstract DbParameter AddTypedParameter(string parameterName, Db2Type type);

        /// <summary>
        /// Applies precision and scale to a parameter created by <see cref="AddTypedParameter"/>.
        /// </summary>
        /// <remarks>
        /// This is provider specific because some providers (for example <c>OleDbParameter</c>) hide
        /// <see cref="DbParameter.Precision"/> and <see cref="DbParameter.Scale"/> instead of overriding them.
        /// </remarks>
        /// <param name="parameter">The parameter to update.</param>
        /// <param name="precision">The maximum number of digits used to represent the value.</param>
        /// <param name="scale">The number of decimal places to which the value is resolved.</param>
        protected abstract void SetPrecisionAndScale(DbParameter parameter, byte precision, byte scale);

        /// <inheritdoc />
        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Releases the resources used by this instance.
        /// </summary>
        /// <param name="disposing"><see langword="true"/> when called from <see cref="Dispose()"/>; <see langword="false"/> when called from a finalizer.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (IsDisposed) return;
            IsDisposed = true;

            if (disposing)
                Command.Dispose();
        }
    }
}
