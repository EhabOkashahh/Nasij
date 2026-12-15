namespace NasijGradProject.Tests.Journey;

/// <summary>
/// A fact that needs a disposable local PostgreSQL database. Without JOURNEY_TEST_PG it is reported as
/// SKIPPED (not passed). When JOURNEY_TEST_PG is set, every test fails loudly if the database is unreachable.
/// </summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public const string VariableName = "JOURNEY_TEST_PG";

    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(VariableName)))
            Skip = VariableName + " is not set. Set it to a DISPOSABLE local PostgreSQL connection string.";
    }
}

/// <summary>Shared guard for database tests. Never prints the connection string.</summary>
internal static class PostgresGuard
{
    public static string ConnectionString()
    {
        var value = Environment.GetEnvironmentVariable(PostgresFactAttribute.VariableName);
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException(
                PostgresFactAttribute.VariableName + " is not set; a database test must not run without it.");
        return value;
    }

    public static void FailIfUnreachable(Exception error)
    {
        throw new InvalidOperationException(
            PostgresFactAttribute.VariableName + " is set but the disposable local PostgreSQL database is unreachable (" +
            error.GetType().Name + "). Start the database or unset the variable.", error);
    }
}
