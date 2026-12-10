// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using OpenDb2.Enums;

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
        {
            ArgumentNullException.ThrowIfNull(command);

            if (command is not IDb2PrecisionCommand precisionCommand)
                throw new NotSupportedException($"{command.GetType().Name} does not support parameters with explicit precision and scale (it does not implement {nameof(IDb2PrecisionCommand)}).");

            precisionCommand.AddParam(parameterName, type, precision, scale, value);
        }
    }
}
