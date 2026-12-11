// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using OpenDb2.Enums;
using OpenDb2.Interfaces.Windows;
using System.Data;
using System.Data.Common;
using System.Data.OleDb;
using System.Runtime.Versioning;

namespace OpenDb2.Drivers.Windows
{
    /// <summary>
    /// Windows-specific DB2 command implementation backed by <see cref="OleDbCommand"/>.
    /// </summary>
    /// <remarks>
    /// OleDb binds parameters by position: add them in the same order as the placeholders in the command text.
    /// </remarks>
    /// <param name="command">The underlying <see cref="OleDbCommand"/> to execute. It is disposed together with this instance.</param>
    [SupportedOSPlatform("windows")]
    public class WinDb2Command(OleDbCommand command) : Db2CommandBase<OleDbCommand>(command), IWinDb2Command
    {
        /// <inheritdoc />
        public void AddParam(string parameterName, WinDb2Type type, object? value)
        {
            ThrowIfDisposed();
            Command.Parameters.Add(parameterName, (OleDbType)type).Value = value ?? DBNull.Value;
        }

        /// <inheritdoc />
        public void AddParam(string parameterName, WinDb2Type type, int size, object? value)
        {
            ThrowIfDisposed();
            Command.Parameters.Add(parameterName, (OleDbType)type, size).Value = value ?? DBNull.Value;
        }

        /// <inheritdoc />
        public void AddParam(string parameterName, WinDb2Type type, int size, ParameterDirection direction)
        {
            ThrowIfDisposed();
            Command.Parameters.Add(parameterName, (OleDbType)type, size).Direction = direction;
        }

        /// <inheritdoc />
        public override DbDataAdapter CreateDataAdapter()
        {
            ThrowIfDisposed();
            return new OleDbDataAdapter(Command);
        }

        /// <inheritdoc />
        protected override DbParameter AddTypedParameter(string parameterName, Db2Type type)
            => Command.Parameters.Add(parameterName, (OleDbType)Db2TypeMapper.ToWindows(type));

        /// <inheritdoc />
        protected override void SetPrecisionAndScale(DbParameter parameter, byte precision, byte scale)
        {
            // OleDbParameter hides DbParameter.Precision/Scale with 'new': set them through the concrete type.
            ArgumentNullException.ThrowIfNull(parameter);
            var oleDbParameter = (OleDbParameter)parameter;
            oleDbParameter.Precision = precision;
            oleDbParameter.Scale = scale;
        }
    }
}
