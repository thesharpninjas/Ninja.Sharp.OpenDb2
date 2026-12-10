// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using OpenDb2.Enums;

namespace OpenDb2.Interfaces
{
    /// <summary>
    /// Optional capability of an <see cref="IDb2Command"/>: adding parameters with explicit precision and scale.
    /// </summary>
    /// <remarks>
    /// Kept separate from <see cref="IDb2Command"/> so that existing implementations of that interface
    /// remain compatible. Callers normally use the
    /// <see cref="Db2CommandExtensions.AddParam(IDb2Command, string, Db2Type, byte, byte, object?)"/> extension method.
    /// Both built-in drivers implement this interface.
    /// </remarks>
    public interface IDb2PrecisionCommand
    {
        /// <summary>
        /// Adds an input parameter with explicit precision and scale, typically used for
        /// <see cref="Db2Type.Decimal"/> and <see cref="Db2Type.Numeric"/> values so that
        /// fractional digits are not lost.
        /// </summary>
        /// <param name="parameterName">The name of the parameter to add.</param>
        /// <param name="type">The platform-agnostic data type.</param>
        /// <param name="precision">The maximum number of digits used to represent the value.</param>
        /// <param name="scale">The number of decimal places to which the value is resolved.</param>
        /// <param name="value">The value of the parameter.</param>
        void AddParam(string parameterName, Db2Type type, byte precision, byte scale, object? value);
    }
}
