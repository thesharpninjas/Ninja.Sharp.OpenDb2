// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using IBM.Data.Db2;
using OpenDb2.Enums;
using OpenDb2.Interfaces.Linux;
using System.Data;
using System.Data.Common;

namespace OpenDb2.Drivers.Linux
{
    /// <summary>
    /// Linux DB2 command implementation backed by <see cref="DB2Command"/> (IBM.Data.Db2).
    /// </summary>
    /// <param name="command">The underlying <see cref="DB2Command"/> to execute. It is disposed together with this instance.</param>
    public class LnxDb2Command(DB2Command command) : Db2CommandBase<DB2Command>(command), ILnxDb2Command
    {
        /// <inheritdoc />
        public void AddParam(string parameterName, LnxDb2Type type, object? value)
        {
            ThrowIfDisposed();
            Command.Parameters.Add(parameterName, (DB2Type)type).Value = value ?? DBNull.Value;
        }

        /// <inheritdoc />
        public void AddParam(string parameterName, LnxDb2Type type, int size, object? value)
        {
            ThrowIfDisposed();
            Command.Parameters.Add(parameterName, (DB2Type)type, size).Value = value ?? DBNull.Value;
        }

        /// <inheritdoc />
        public void AddParam(string parameterName, LnxDb2Type type, int size, ParameterDirection direction)
        {
            ThrowIfDisposed();
            Command.Parameters.Add(parameterName, (DB2Type)type, size).Direction = direction;
        }

        /// <inheritdoc />
        public override DbDataAdapter CreateDataAdapter()
        {
            ThrowIfDisposed();
            return new DB2DataAdapter(Command);
        }

        /// <inheritdoc />
        protected override DbParameter AddTypedParameter(string parameterName, Db2Type type)
            => Command.Parameters.Add(parameterName, (DB2Type)Db2TypeMapper.ToLinux(type));

        /// <inheritdoc />
        protected override void SetPrecisionAndScale(DbParameter parameter, byte precision, byte scale)
        {
            ArgumentNullException.ThrowIfNull(parameter);
            var db2Parameter = (DB2Parameter)parameter;
            db2Parameter.Precision = precision;
            db2Parameter.Scale = scale;
        }
    }
}
