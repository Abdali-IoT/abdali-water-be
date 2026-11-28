using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using Common.Dto;
using Common.Mapper;
using DataAccess.Common.Interface;
using Npgsql;
using Service.Interface;

namespace Service.Implementation;

public class TelemetryService(
    NpgsqlDataSource dataSource,
    IReportRepository reportRepository,
    ITelemetryRepository telemetryRepository) : ITelemetryService
{
    private const string ChannelName = "telemetry_changed";
    private const string EventName = "telemetry";
    private const string HeartbeatEventName = "heartbeat";
    private const int HeartbeatIntervalMs = 15_000;

    public async Task IngestTelemetryAsync(string payload, CancellationToken cancellationToken =  default)
    {
        await telemetryRepository.IngestTelemetryAsync(payload, cancellationToken);
    }

    public async IAsyncEnumerable<SseItem<LatestDeviceReportDto[]>> StreamLatestDeviceReportAsync(Guid userId,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        bool hasChanges = true;
        await using var listenerConnection = await dataSource.OpenConnectionAsync(cancellationToken);
        listenerConnection.Notification += (_, notification) =>
        {
            if (notification.Channel == ChannelName)
            {
                hasChanges = true;
            }
        };

        // Subscribe to PostgreSQL notifications.
        await using (var command = new NpgsqlCommand($"LISTEN {ChannelName};", listenerConnection))
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            if (hasChanges)
            {
                hasChanges = false;

                var report = await reportRepository.GetLatestDevicesReading(
                    userId,
                    cancellationToken);

                yield return new SseItem<LatestDeviceReportDto[]>(
                    [.. report.Select(x => x.ToDto())], eventType: EventName);
                continue;
            }

            // Wait for a database notification.
            var received = await listenerConnection.WaitAsync(HeartbeatIntervalMs, cancellationToken);

            if (!received && !hasChanges)
            {
                // Keep the SSE connection alive.
                yield return new SseItem<LatestDeviceReportDto[]>([], eventType: HeartbeatEventName);
            }
        }
    }
}
