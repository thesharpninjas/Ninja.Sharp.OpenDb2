// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using IBM.Data.Db2;
using OpenDb2.Interfaces.Linux;

namespace OpenDb2.Drivers.Linux
{
    /// <summary>
    /// Linux DB2 transaction wrapper around <see cref="DB2Transaction"/>.
    /// </summary>
    /// <param name="transaction">The underlying <see cref="DB2Transaction"/>. It is disposed together with this instance.</param>
    public class LnxDb2Transaction(DB2Transaction transaction)
        : Db2TransactionBase<DB2Transaction>(transaction), ILnxDb2Transaction
    {
    }
}
