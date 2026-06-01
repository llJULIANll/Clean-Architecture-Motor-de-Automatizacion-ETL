namespace ETL.Infrastructure.Persistence.Types
{
    public static class SqlTypes
    {
        public const string UniqueIdentifier = "uniqueidentifier";
        public const string Date = "date";
        public const string DateTime2 = "datetime2";
        public const string SmallInt = "smallint";
        public const string TinyInt = "tinyint";
        public const string Int = "int";
        public const string Bit = "bit";

        public const string NVarCharMax = "nvarchar(max)";
        public static string NVarChar(int length)
            => $"nvarchar({length})";

        public static string Decimal(int precision, int scale)
            => $"decimal({precision}, {scale})";
    }
}
