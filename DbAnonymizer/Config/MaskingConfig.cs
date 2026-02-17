using System.Collections.Generic;

namespace DbAnonymizer.Config;

// Represents the root of the configuration file
public class MaskingConfig
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseType { get; set; } = "PostgreSQL"; // Default to PostgreSQL
    public List<TableConfig> Tables { get; set; } = new();
}

// Represents a table to be anonymized
public class TableConfig
{
    public string Schema { get; set; } = "public";
    public string TableName { get; set; } = string.Empty;
    public string PrimaryKeyColumn { get; set; } = "Id"; // Needed for updates
    public List<ColumnConfig> Columns { get; set; } = new();
}

// Represents a column and its masking strategy
public class ColumnConfig
{
    public string ColumnName { get; set; } = string.Empty;
    public string Strategy { get; set; } = "RandomString"; // e.g., "FakeName", "FakeEmail", "Static:Value"
    public string? FixedValue { get; set; } // Used if Strategy is "Fixed"
}
