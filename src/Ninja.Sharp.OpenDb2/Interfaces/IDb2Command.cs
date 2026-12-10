// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using OpenDb2.Enums;
using System.Data;
using System.Data.Common;

namespace OpenDb2.Interfaces
{
    /// <summary>
    /// Represents a command to be executed against a DB2 database.
    /// </summary>
    /// <remarks>
    /// <para>
    /// On Windows (OleDb) parameters are bound by position, not by name: add them in the same order as the
    /// <c>?</c> placeholders in the command text. Parameter names are still used by <see cref="ReadParam"/>.
    /// </para>
    /// <para>
    /// A <see langword="null"/> parameter value is sent as <see cref="DBNull.Value"/>.
    /// Every member throws <see cref="ObjectDisposedException"/> once the command has been disposed.
    /// </para>
    /// <para>
    /// For parameters with explicit precision and scale, see
    /// <see cref="Db2CommandExtensions.AddParam(IDb2Command, string, Db2Type, byte, byte, object?)"/>.
    /// </para>
    /// </remarks>
    public interface IDb2Command : IDisposable
    {
        /// <summary>
        /// Adds an input parameter whose provider type is inferred from <paramref name="value"/>.
        /// </summary>
        /// <param name="parameterName">The name of the parameter to add.</param>
        /// <param name="value">The value of the parameter to add.</param>
        void AddParam(string parameterName, object? value);

        /// <summary>
        /// Adds an input parameter using a platform-agnostic <see cref="Db2Type"/>, mapped to the
        /// provider type of the current driver.
        /// </summary>
        /// <param name="parameterName">The name of the parameter to add.</param>
        /// <param name="type">The platform-agnostic data type.</param>
        /// <param name="value">The value of the parameter.</param>
        void AddParam(string parameterName, Db2Type type, object? value);

        /// <summary>
        /// Adds an input parameter using a platform-agnostic <see cref="Db2Type"/> with a specified size.
        /// </summary>
        /// <param name="parameterName">The name of the parameter to add.</param>
        /// <param name="type">The platform-agnostic data type.</param>
        /// <param name="size">The maximum size, in bytes or characters, of the value.</param>
        /// <param name="value">The value of the parameter.</param>
        void AddParam(string parameterName, Db2Type type, int size, object? value);

        /// <summary>
        /// Adds a parameter without a value, typically an output or return-value parameter,
        /// using a platform-agnostic <see cref="Db2Type"/>.
        /// </summary>
        /// <param name="parameterName">The name of the parameter to add.</param>
        /// <param name="type">The platform-agnostic data type.</param>
        /// <param name="size">The maximum size, in bytes or characters, of the value.</param>
        /// <param name="direction">The direction of the parameter.</param>
        void AddParam(string parameterName, Db2Type type, int size, ParameterDirection direction);

        /// <summary>
        /// Retrieves the value of a parameter with the specified name, typically after execution for output parameters.
        /// </summary>
        /// <param name="parameterName">The name of the parameter to retrieve.</param>
        /// <returns>The value of the specified parameter, or <see langword="null"/> if no value has been set.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="parameterName"/> is null, empty, whitespace, or not a parameter of this command.</exception>
        object? ReadParam(string parameterName);

        /// <summary>
        /// Executes the command against the database and returns the number of rows affected.
        /// </summary>
        /// <param name="cancellationToken">A token to cancel the operation.</param>
        /// <returns>A task whose result is the number of rows affected.</returns>
        Task<int> ExecuteNonQuery(CancellationToken cancellationToken = default);

        /// <summary>
        /// Executes the command against the database and returns a data reader for reading the results.
        /// </summary>
        /// <param name="cancellationToken">A token to cancel the operation.</param>
        /// <returns>A task whose result is a <see cref="DbDataReader"/> over the results. Dispose it when done.</returns>
        Task<DbDataReader> ExecuteReader(CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates a data adapter that uses this command as its select command.
        /// </summary>
        /// <returns>A <see cref="DbDataAdapter"/> associated with the command. Dispose it when done.</returns>
        DbDataAdapter CreateDataAdapter();
    }
}
