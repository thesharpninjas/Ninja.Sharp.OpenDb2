// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

namespace OpenDb2.Interfaces
{
    /// <summary>
    /// Optional capabilities of an <see cref="IDb2Command"/>: scalar execution and command timeout.
    /// </summary>
    /// <remarks>
    /// Kept separate from <see cref="IDb2Command"/> so that existing implementations of that interface
    /// remain compatible. Callers normally use the extension methods in <see cref="Db2CommandExtensions"/>
    /// (<c>ExecuteScalar</c>, <c>ExecuteScalar&lt;T&gt;</c>, <c>SetCommandTimeout</c>, <c>GetCommandTimeout</c>).
    /// Both built-in drivers implement this interface.
    /// </remarks>
    public interface IDb2ExtendedCommand
    {
        /// <summary>
        /// Gets or sets the time, in seconds, to wait for the command to execute before it is cancelled
        /// and an error is raised. <c>0</c> means no limit. The provider default is 30 seconds.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is negative.</exception>
        int CommandTimeout { get; set; }

        /// <summary>
        /// Executes the command and returns the first column of the first row of the result set.
        /// </summary>
        /// <param name="cancellationToken">A token to cancel the operation.</param>
        /// <returns>
        /// The value of the first column of the first row, <see cref="DBNull.Value"/> when that value is SQL <c>NULL</c>,
        /// or <see langword="null"/> when the result set is empty.
        /// </returns>
        Task<object?> ExecuteScalar(CancellationToken cancellationToken = default);
    }
}
