// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using OpenDb2.Drivers;
using OpenDb2.Enums;
using OpenDb2.Interfaces;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

namespace Ninja.Sharp.OpenDb2.Tests.Fakes
{
    // In-memory ADO.NET provider used to test the provider-independent base classes on any OS, without Db2.

    internal sealed class FakeDbConnection : DbConnection
    {
        private ConnectionState _state = ConnectionState.Closed;

        public int OpenCount { get; private set; }

        public int CloseCount { get; private set; }

        public bool IsDisposed { get; private set; }

        public IsolationLevel? LastIsolationLevel { get; private set; }

        public void SetState(ConnectionState state) => _state = state;

        [AllowNull]
        public override string ConnectionString { get; set; } = string.Empty;

        public override string Database => "FAKE";

        public override string DataSource => "fake";

        public override string ServerVersion => "0";

        public override ConnectionState State => _state;

        public override void Open()
        {
            if (_state == ConnectionState.Open)
                throw new InvalidOperationException("The connection is already open.");

            _state = ConnectionState.Open;
            OpenCount++;
        }

        public override void Close()
        {
            _state = ConnectionState.Closed;
            CloseCount++;
        }

        public override void ChangeDatabase(string databaseName) => throw new NotSupportedException();

        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel)
        {
            LastIsolationLevel = isolationLevel;
            return new FakeDbTransaction(this, isolationLevel);
        }

        protected override DbCommand CreateDbCommand() => new FakeDbCommand { Connection = this };

        protected override void Dispose(bool disposing)
        {
            IsDisposed = true;
            base.Dispose(disposing);
        }
    }

    internal sealed class FakeDbTransaction(FakeDbConnection connection, IsolationLevel isolationLevel) : DbTransaction
    {
        private FakeDbConnection? _connection = connection;

        public bool Committed { get; private set; }

        public bool RolledBack { get; private set; }

        public bool IsDisposed { get; private set; }

        public override IsolationLevel IsolationLevel { get; } = isolationLevel;

        // Like real providers, a completed transaction no longer references its connection.
        protected override DbConnection? DbConnection => _connection;

        public override void Commit()
        {
            Committed = true;
            _connection = null;
        }

        public override void Rollback()
        {
            RolledBack = true;
            _connection = null;
        }

        protected override void Dispose(bool disposing)
        {
            IsDisposed = true;
            base.Dispose(disposing);
        }
    }

    internal sealed class FakeDbCommand : DbCommand
    {
        private readonly FakeParameterCollection _parameters = new();

        public object? ScalarResult { get; set; }

        public int NonQueryResult { get; set; }

        public bool IsDisposed { get; private set; }

        [AllowNull]
        public override string CommandText { get; set; } = string.Empty;

        public override int CommandTimeout { get; set; } = 30;

        public override CommandType CommandType { get; set; } = CommandType.Text;

        public override bool DesignTimeVisible { get; set; }

        public override UpdateRowSource UpdatedRowSource { get; set; }

        protected override DbConnection? DbConnection { get; set; }

        protected override DbParameterCollection DbParameterCollection => _parameters;

        protected override DbTransaction? DbTransaction { get; set; }

        public override void Cancel()
        {
        }

        public override int ExecuteNonQuery() => NonQueryResult;

        public override object? ExecuteScalar() => ScalarResult;

        public override void Prepare()
        {
        }

        protected override DbParameter CreateDbParameter() => new FakeDbParameter();

        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
        {
            // The reader keeps its own reference to the rows: disposing the table does not invalidate it.
            using var table = new DataTable();
            table.Columns.Add("VALUE", typeof(object));
            if (ScalarResult is not null)
                table.Rows.Add(ScalarResult);
            return table.CreateDataReader();
        }

        protected override void Dispose(bool disposing)
        {
            IsDisposed = true;
            base.Dispose(disposing);
        }
    }

    internal sealed class FakeDbParameter : DbParameter
    {
        public override DbType DbType { get; set; }

        public override ParameterDirection Direction { get; set; } = ParameterDirection.Input;

        public override bool IsNullable { get; set; }

        [AllowNull]
        public override string ParameterName { get; set; } = string.Empty;

        public override int Size { get; set; }

        [AllowNull]
        public override string SourceColumn { get; set; } = string.Empty;

        public override bool SourceColumnNullMapping { get; set; }

        public override object? Value { get; set; }

        // DbParameter's own Precision/Scale ignore assignments: store them like real providers do.
        public override byte Precision { get; set; }

        public override byte Scale { get; set; }

        public Db2Type? Db2Type { get; set; }

        public override void ResetDbType()
        {
        }
    }

    internal sealed class FakeParameterCollection : DbParameterCollection
    {
        private readonly List<DbParameter> _items = [];

        public override int Count => _items.Count;

        public override object SyncRoot => _items;

        public override int Add(object value)
        {
            _items.Add((DbParameter)value);
            return _items.Count - 1;
        }

        public override void AddRange(Array values)
        {
            foreach (var value in values)
                Add(value);
        }

        public override void Clear() => _items.Clear();

        public override bool Contains(object value) => _items.Contains((DbParameter)value);

        public override bool Contains(string value) => IndexOf(value) >= 0;

        public override void CopyTo(Array array, int index) => ((System.Collections.ICollection)_items).CopyTo(array, index);

        public override System.Collections.IEnumerator GetEnumerator() => _items.GetEnumerator();

        public override int IndexOf(object value) => _items.IndexOf((DbParameter)value);

        public override int IndexOf(string parameterName) => _items.FindIndex(p => p.ParameterName == parameterName);

        public override void Insert(int index, object value) => _items.Insert(index, (DbParameter)value);

        public override void Remove(object value) => _items.Remove((DbParameter)value);

        public override void RemoveAt(int index) => _items.RemoveAt(index);

        public override void RemoveAt(string parameterName) => _items.RemoveAt(IndexOf(parameterName));

        protected override DbParameter GetParameter(int index) => _items[index];

        protected override DbParameter GetParameter(string parameterName) => _items[IndexOf(parameterName)];

        protected override void SetParameter(int index, DbParameter value) => _items[index] = value;

        protected override void SetParameter(string parameterName, DbParameter value) => _items[IndexOf(parameterName)] = value;
    }

    // ---- Wrappers built on the library base classes ------------------------------------------

    internal sealed class FakeDb2Transaction(FakeDbTransaction transaction) : Db2TransactionBase<FakeDbTransaction>(transaction)
    {
    }

    internal sealed class FakeDb2Command(FakeDbCommand command) : Db2CommandBase<FakeDbCommand>(command)
    {
        public FakeDbCommand Provider => Command;

        public override DbDataAdapter CreateDataAdapter() => throw new NotSupportedException();

        protected override DbParameter AddTypedParameter(string parameterName, Db2Type type)
        {
            var parameter = new FakeDbParameter { ParameterName = parameterName, Db2Type = type };
            Command.Parameters.Add(parameter);
            return parameter;
        }

        protected override void SetPrecisionAndScale(DbParameter parameter, byte precision, byte scale)
        {
            parameter.Precision = precision;
            parameter.Scale = scale;
        }
    }

    /// <summary>A connection built on <see cref="Db2ConnectionBase{TConnection, TCommand, TTransaction}"/> with every feature.</summary>
    internal sealed class FakeDb2Connection(FakeDbConnection connection)
        : Db2ConnectionBase<FakeDbConnection, FakeDbCommand, FakeDbTransaction>(connection)
    {
        protected override IDb2Transaction BeginTransactionCore() => new FakeDb2Transaction(BeginProviderTransaction());

        protected override IDb2Transaction BeginTransactionCore(IsolationLevel isolationLevel)
            => new FakeDb2Transaction(BeginProviderTransaction(isolationLevel));

        protected override IDb2Command CreateCommandCore(string commandText, CommandType commandType)
            => new FakeDb2Command(CreateProviderCommand(commandText, commandType));

        protected override IDb2Command CreateCommandCore(string commandText, CommandType commandType, IDb2Transaction transaction)
            => new FakeDb2Command(CreateProviderCommand(commandText, commandType, transaction));
    }

    /// <summary>A derived class written before 1.4.0: it does not override the isolation-level overload.</summary>
    internal sealed class LegacyFakeDb2Connection(FakeDbConnection connection)
        : Db2ConnectionBase<FakeDbConnection, FakeDbCommand, FakeDbTransaction>(connection)
    {
        protected override IDb2Transaction BeginTransactionCore() => new FakeDb2Transaction(BeginProviderTransaction());

        protected override IDb2Command CreateCommandCore(string commandText, CommandType commandType)
            => new FakeDb2Command(CreateProviderCommand(commandText, commandType));

        protected override IDb2Command CreateCommandCore(string commandText, CommandType commandType, IDb2Transaction transaction)
            => new FakeDb2Command(CreateProviderCommand(commandText, commandType, transaction));
    }
}
