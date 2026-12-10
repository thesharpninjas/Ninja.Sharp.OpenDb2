// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using OpenDb2.Interfaces.Windows;
using System.Data.OleDb;
using System.Runtime.Versioning;

namespace OpenDb2.Drivers.Windows
{
    /// <summary>
    /// Windows-specific DB2 transaction wrapper around <see cref="OleDbTransaction"/>.
    /// </summary>
    /// <param name="transaction">The underlying <see cref="OleDbTransaction"/>. It is disposed together with this instance.</param>
    [SupportedOSPlatform("windows")]
    public class WinDb2Transaction(OleDbTransaction transaction)
        : Db2TransactionBase<OleDbTransaction>(transaction), IWinDb2Transaction
    {
    }
}
