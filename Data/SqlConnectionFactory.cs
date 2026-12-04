namespace PlacementManagement.Data;

public interface IDbConnectionFactory
{
    /// <summary>Returns a NEW, unopened connection. Callers own and dispose it.</summary>
    SqlConnection Create();
}

public class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("PlacementDb")
            ?? throw new InvalidOperationException("Connection string 'PlacementDb' is missing from configuration.");
    }

    public SqlConnection Create() => new(_connectionString);
}
