// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

namespace OpenDb2.Enums
{
    /// <summary>
    /// Platform-agnostic DB2 data types. These are automatically mapped at runtime
    /// to the appropriate platform-specific type (<see cref="WinDb2Type"/> or <see cref="LnxDb2Type"/>).
    /// </summary>
    public enum Db2Type
    {
        SmallInt,
        Integer,
        BigInt,
        Real,
        Double,
        Decimal,
        Numeric,
        Char,
        VarChar,
        LongVarChar,
        Binary,
        VarBinary,
        LongVarBinary,
        Date,
        Time,
        Timestamp,
        Clob,
        Blob,
        Xml,
        Boolean,

        // Added in 1.4.0: keep new members at the end so existing numeric values do not change.

        /// <summary>Fixed-length double-byte character string (GRAPHIC).</summary>
        Graphic,

        /// <summary>Variable-length double-byte character string (VARGRAPHIC).</summary>
        VarGraphic,

        /// <summary>Long variable-length double-byte character string (LONG VARGRAPHIC).</summary>
        LongVarGraphic,

        /// <summary>Double-byte character large object (DBCLOB).</summary>
        DbClob
    }
}
