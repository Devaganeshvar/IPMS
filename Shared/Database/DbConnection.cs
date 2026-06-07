namespace IPMS.Core.Database;

/// <summary>
/// SQL Server connection factory. Callers own and dispose the returned connection.
/// </summary>
public static class DbConnection
{
    private static string _connectionString = string.Empty;

    public static void Initialize(string connectionString)
    {
        _connectionString = connectionString;
    }

    public static SqlConnection GetConnection()
    {
        var connection = new SqlConnection(_connectionString);
        connection.Open();

        return connection;
    }

    public static async Task<SqlConnection> GetConnectionAsync()
    {
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        return connection;
    }

    public static bool TestConnection()
    {
        try
        {
            using var connection = GetConnection();
            return connection.State == ConnectionState.Open;
        }
        catch
        {
            return false;
        }
    }
}
