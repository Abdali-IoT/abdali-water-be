using System.Data;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Dapper;
using DataAccess.Common.Entity;
using DataAccess.Common.Interface;
using DataAccess.Query;
using Npgsql;

namespace DataAccess.Repository;

public class ReportRepository(NpgsqlDataSource dataSource) : IReportRepository
{
    public async Task<IEnumerable<LatestDeviceReportEntity>> GetLatestDevicesReading(Guid userId,
        CancellationToken cancellationToken)
    {
        var sql = ReportQuery.GetLatestDevicesReadingSql;
        var command = new CommandDefinition(sql, new { userId }, cancellationToken: cancellationToken);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QueryAsync<LatestDeviceReportEntity>(command);
    }
}
