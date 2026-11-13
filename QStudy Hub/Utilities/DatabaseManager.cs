using MySqlConnector;

namespace QStudy_Hub.Utilities;

public sealed class DatabaseManager
{
    public async Task<T> InTransactionAsync<T>(Func<MySqlConnection, MySqlTransaction, Task<T>> operation, CancellationToken cancellationToken = default)
    {
        await using var connection = new MySqlConnection(DatabaseSettings.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            var result = await operation(connection, transaction);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task InTransactionAsync(Func<MySqlConnection, MySqlTransaction, Task> operation, CancellationToken cancellationToken = default)
    {
        await InTransactionAsync(async (connection, transaction) => { await operation(connection, transaction); return true; }, cancellationToken);
    }
}
