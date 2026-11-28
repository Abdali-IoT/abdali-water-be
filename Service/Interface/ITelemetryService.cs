using System.Net.ServerSentEvents;
using Common.Dto;
using DataAccess.Common.Entity;

namespace Service.Interface;

public interface ITelemetryService
{
    public Task IngestTelemetryAsync(string payload, CancellationToken cancellationToken); 
    
    public IAsyncEnumerable<SseItem<LatestDeviceReportDto[]>>
        StreamLatestDeviceReportAsync(Guid userId, CancellationToken cancellationToken);
}