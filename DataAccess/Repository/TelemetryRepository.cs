using System.Data;
using Dapper;
using DataAccess.Common.Interface;
using Npgsql;

namespace DataAccess.Repository;

public class TelemetryRepository(NpgsqlDataSource dataSource) : ITelemetryRepository
{
    public async Task IngestTelemetryAsync(string payload, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string sql = """
                     SELECT *
                     FROM public.ingest_telemetry(@Payload::jsonb);
                     """;

        var parameters = new DynamicParameters();
        parameters.Add("Payload", payload, DbType.String);

        var command = new CommandDefinition(
            commandText: sql,
            parameters: parameters,
            commandType: CommandType.Text,
            cancellationToken: cancellationToken);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await connection.QuerySingleAsync(command);
    }
}
