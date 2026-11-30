namespace backend.Configuration;

public static class DatabaseConfiguration
{
    public static string GetRequiredPostgresConnectionString(
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("PostgresConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "The PostgreSQL connection string is not configured. " +
                "For local development, set the User Secret " +
                "'ConnectionStrings:PostgresConnection'.");
        }

        return connectionString;
    }
}
