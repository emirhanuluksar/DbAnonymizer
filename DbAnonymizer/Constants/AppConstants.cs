namespace DbAnonymizer.Constants;

public static class AppConstants
{
    // Configuration Keys
    public const string DefaultConfigFile = "masking-config.json";
    public const string ConnectionStringKey = "ConnectionString";
    public const string DatabaseTypeKey = "DatabaseType";
    
    // Database Defaults
    public const string DefaultSchema = "public";
    public const string PostgreSql = "PostgreSQL";
    public const string SqlServer = "SQLServer";
    public const string MaintenanceDatabase = "postgres";

    // Strategies
    public const string StrategyEmail = "email";
    public const string StrategyName = "name";
    public const string StrategyPhone = "phone";
    public const string StrategyPhoneNumber = "phonenumber";
    public const string StrategyAddress = "address";
    public const string StrategyRandomString = "randomstring";
    public const string StrategyFixed = "fixed";

    // CLI Arguments
    public const string ArgDryRun = "--dry-run";
    public const string ArgForce = "--force";
    public const string ArgConfigPrefix = "--config=";
}
