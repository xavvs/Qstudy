using MySqlConnector;

var connectionString = Environment.GetEnvironmentVariable("QSTUDY_DB_CONNECTION_STRING");
if (string.IsNullOrWhiteSpace(connectionString))
{
    var builder = new MySqlConnectionStringBuilder
    {
        Server = Environment.GetEnvironmentVariable("QSTUDY_DB_HOST") ?? "127.0.0.1",
        Port = uint.TryParse(Environment.GetEnvironmentVariable("QSTUDY_DB_PORT"), out var port) ? port : 3306,
        Database = Environment.GetEnvironmentVariable("QSTUDY_DB_NAME") ?? "qstudyhub",
        UserID = Environment.GetEnvironmentVariable("QSTUDY_DB_USER") ?? "root",
        Password = Environment.GetEnvironmentVariable("QSTUDY_DB_PASSWORD") ?? string.Empty,
        SslMode = MySqlSslMode.Preferred,
        AllowUserVariables = true
    };
    connectionString = builder.ConnectionString;
}

await using var connection = new MySqlConnection(connectionString);
await connection.OpenAsync();
Console.WriteLine($"CONNECTED {connection.Database}");
var migration = File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QStudyHub/sql/2026-04-complete-schema-compatibility.sql")));
foreach (var statement in migration.Split(';').Select(item => item.Trim()).Where(item => item.Length > 0))
{
    await using var command = connection.CreateCommand();
    command.CommandText = statement;
    await command.ExecuteNonQueryAsync();
}
Console.WriteLine("MIGRATION_APPLIED");
await using var verify = connection.CreateCommand();
verify.CommandText = "SELECT TABLE_NAME,COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND ((TABLE_NAME='schedules' AND COLUMN_NAME IN ('title','schedule_type','starts_at','ends_at')) OR (TABLE_NAME='reviewers' AND COLUMN_NAME='category') OR (TABLE_NAME='assignments' AND COLUMN_NAME='priority')) ORDER BY TABLE_NAME,COLUMN_NAME";
await using var reader = await verify.ExecuteReaderAsync();
while (await reader.ReadAsync()) Console.WriteLine($"{reader.GetString(0)}.{reader.GetString(1)}");
