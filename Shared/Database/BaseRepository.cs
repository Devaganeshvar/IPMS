using IPMS.Core.Interfaces;

namespace IPMS.Core.Database;

/// <summary>
/// Generic base repository used by SQL Server-backed feature repositories.
/// </summary>
public abstract class BaseRepository<T> : IRepository<T> where T : BaseModel
{
    protected readonly string _tbl;
    protected readonly string _pk;

    protected BaseRepository(string tableName, string primaryKeyColumn)
    {
        _tbl = tableName;
        _pk = primaryKeyColumn;
    }

    protected abstract T Map(SqlDataReader reader);

    public T? GetById(int id)
    {
        using var connection = DbConnection.GetConnection();
        using var command = new SqlCommand($"SELECT * FROM {_tbl} WHERE {_pk}=@id", connection);

        command.Parameters.AddWithValue("@id", id);

        using var reader = command.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public List<T> GetAll()
    {
        var records = new List<T>();

        using var connection = DbConnection.GetConnection();
        using var command = new SqlCommand($"SELECT * FROM {_tbl} ORDER BY {_pk} DESC", connection);
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            records.Add(Map(reader));
        }

        return records;
    }

    protected List<T> Query(string sql, Action<SqlParameterCollection>? configureParameters = null)
    {
        var records = new List<T>();

        using var connection = DbConnection.GetConnection();
        using var command = new SqlCommand(sql, connection);

        configureParameters?.Invoke(command.Parameters);

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            records.Add(Map(reader));
        }

        return records;
    }

    protected int SP(string name, Action<SqlParameterCollection> configureParameters)
    {
        using var connection = DbConnection.GetConnection();
        using var command = new SqlCommand(name, connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        configureParameters(command.Parameters);

        using var reader = command.ExecuteReader();
        return reader.Read() ? reader.GetInt32(0) : -1;
    }

    protected void Exec(string sql, Action<SqlParameterCollection>? configureParameters = null)
    {
        using var connection = DbConnection.GetConnection();
        using var command = new SqlCommand(sql, connection);

        configureParameters?.Invoke(command.Parameters);
        command.ExecuteNonQuery();
    }

    protected static string Str(SqlDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? string.Empty : reader.GetString(ordinal);
    }

    protected static int Int(SqlDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? 0 : reader.GetInt32(ordinal);
    }

    protected static decimal Dec(SqlDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? 0m : reader.GetDecimal(ordinal);
    }

    protected static bool Bit(SqlDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return !reader.IsDBNull(ordinal) && reader.GetBoolean(ordinal);
    }

    protected static DateTime? Dt(SqlDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);
    }
}
