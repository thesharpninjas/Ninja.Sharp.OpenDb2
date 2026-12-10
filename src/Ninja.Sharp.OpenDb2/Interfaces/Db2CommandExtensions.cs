// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using OpenDb2.Enums;
using System.Globalization;

namespace OpenDb2.Interfaces
{
    /// <summary>
    /// Extension methods for <see cref="IDb2Command"/>.
    /// </summary>
    public static class Db2CommandExtensions
    {
        /// <summary>
        /// Adds an input parameter with explicit precision and scale, typically used for
        /// <see cref="Db2Type.Decimal"/> and <see cref="Db2Type.Numeric"/> values so that
        /// fractional digits are not lost.
        /// </summary>
        /// <param name="command">The command to add the parameter to.</param>
        /// <param name="parameterName">The name of the parameter to add.</param>
        /// <param name="type">The platform-agnostic data type.</param>
        /// <param name="precision">The maximum number of digits used to represent the value.</param>
        /// <param name="scale">The number of decimal places to which the value is resolved.</param>
        /// <param name="value">The value of the parameter.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="command"/> is <see langword="null"/>.</exception>
        /// <exception cref="NotSupportedException">Thrown when the command does not implement <see cref="IDb2PrecisionCommand"/>.</exception>
        public static void AddParam(this IDb2Command command, string parameterName, Db2Type type, byte precision, byte scale, object? value)
            => GetCapability<IDb2PrecisionCommand>(command, "parameters with explicit precision and scale")
                .AddParam(parameterName, type, precision, scale, value);

        /// <summary>
        /// Executes the command and returns the first column of the first row of the result set.
        /// </summary>
        /// <param name="command">The command to execute.</param>
        /// <param name="cancellationToken">A token to cancel the operation.</param>
        /// <returns>
        /// The value of the first column of the first row, <see cref="DBNull.Value"/> when that value is SQL <c>NULL</c>,
        /// or <see langword="null"/> when the result set is empty.
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="command"/> is <see langword="null"/>.</exception>
        /// <exception cref="NotSupportedException">Thrown when the command does not implement <see cref="IDb2ExtendedCommand"/>.</exception>
        public static Task<object?> ExecuteScalar(this IDb2Command command, CancellationToken cancellationToken = default)
            => GetCapability<IDb2ExtendedCommand>(command, "scalar execution").ExecuteScalar(cancellationToken);

        /// <summary>
        /// Executes the command and returns the first column of the first row of the result set, converted to <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">
        /// The expected type. Use a nullable type (for example <c>int?</c>) when the value can be SQL <c>NULL</c>.
        /// </typeparam>
        /// <param name="command">The command to execute.</param>
        /// <param name="cancellationToken">A token to cancel the operation.</param>
        /// <returns>
        /// The converted value, or <see langword="default"/> when the result set is empty or the value is SQL <c>NULL</c>.
        /// </returns>
        /// <remarks>
        /// Values that are not already of type <typeparamref name="T"/> are converted with
        /// <see cref="Convert.ChangeType(object, Type, IFormatProvider)"/> using the invariant culture
        /// (for example a DB2 <c>BIGINT</c> read as <see cref="int"/>, or <c>DECIMAL</c> as <see cref="double"/>).
        /// </remarks>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="command"/> is <see langword="null"/>.</exception>
        /// <exception cref="NotSupportedException">Thrown when the command does not implement <see cref="IDb2ExtendedCommand"/>.</exception>
        /// <exception cref="InvalidCastException">Thrown when the value cannot be converted to <typeparamref name="T"/>.</exception>
        /// <exception cref="FormatException">Thrown when a string value is not in a format recognized by <typeparamref name="T"/>.</exception>
        /// <exception cref="OverflowException">Thrown when the value is outside the range of <typeparamref name="T"/>.</exception>
        public static async Task<T?> ExecuteScalar<T>(this IDb2Command command, CancellationToken cancellationToken = default)
        {
            var value = await ExecuteScalar(command, cancellationToken).ConfigureAwait(false);
            return ConvertScalar<T>(value);
        }

        /// <summary>
        /// Sets the time, in seconds, to wait for the command to execute before it is cancelled and an error is raised.
        /// </summary>
        /// <param name="command">The command to configure.</param>
        /// <param name="seconds">The timeout in seconds; <c>0</c> means no limit. The provider default is 30 seconds.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="command"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="seconds"/> is negative.</exception>
        /// <exception cref="NotSupportedException">Thrown when the command does not implement <see cref="IDb2ExtendedCommand"/>.</exception>
        public static void SetCommandTimeout(this IDb2Command command, int seconds)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(seconds);
            GetCapability<IDb2ExtendedCommand>(command, "command timeouts").CommandTimeout = seconds;
        }

        /// <summary>
        /// Gets the time, in seconds, to wait for the command to execute before it is cancelled and an error is raised.
        /// </summary>
        /// <param name="command">The command to inspect.</param>
        /// <returns>The timeout in seconds; <c>0</c> means no limit.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="command"/> is <see langword="null"/>.</exception>
        /// <exception cref="NotSupportedException">Thrown when the command does not implement <see cref="IDb2ExtendedCommand"/>.</exception>
        public static int GetCommandTimeout(this IDb2Command command)
            => GetCapability<IDb2ExtendedCommand>(command, "command timeouts").CommandTimeout;

        internal static T? ConvertScalar<T>(object? value)
        {
            if (value is null || value is DBNull)
                return default;

            if (value is T typed)
                return typed;

            var targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

            if (targetType.IsEnum)
                return (T)Enum.ToObject(targetType, value);

            // Db2 DATE and TIME columns are returned as DateTime and TimeSpan, which Convert.ChangeType cannot turn into
            // DateOnly and TimeOnly.
            if (targetType == typeof(DateOnly) && value is DateTime date)
                return (T)(object)DateOnly.FromDateTime(date);

            if (targetType == typeof(TimeOnly))
            {
                if (value is TimeSpan time)
                    return (T)(object)TimeOnly.FromTimeSpan(time);
                if (value is DateTime dateTime)
                    return (T)(object)TimeOnly.FromDateTime(dateTime);
            }

            return (T)Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
        }

        private static TCapability GetCapability<TCapability>(IDb2Command command, string feature)
            where TCapability : class
        {
            ArgumentNullException.ThrowIfNull(command);

            return command as TCapability
                ?? throw new NotSupportedException($"{command.GetType().Name} does not support {feature} (it does not implement {typeof(TCapability).Name}).");
        }
    }
}
