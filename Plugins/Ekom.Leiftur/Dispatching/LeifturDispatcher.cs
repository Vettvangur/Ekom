using Ekom.Leiftur.Models;
using global::Leiftur.Client;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http;
using System.Threading.Channels;

namespace Ekom.Leiftur.Dispatching;

internal sealed record LeifturWork(string StoreAlias, LeifturConnection Connection, ShopEvent Event,
    string CorrelationId, TaskCompletionSource<LeifturDeliveryResult> Completion);

/// <summary>
/// Sends events to Leiftur from a background queue, so a slow or unreachable Leiftur never holds up a checkout.
/// The queue is in memory: events still waiting when the site stops are lost.
/// </summary>
internal sealed class LeifturDispatcher : BackgroundService
{
    internal const string HttpClientName = "Ekom.Leiftur";

    private readonly Channel<LeifturWork> _queue;
    private readonly LeifturDispatcherOptions _options;
    private readonly IHttpClientFactory _factory;
    private readonly ILogger<LeifturDispatcher> _logger;

    public LeifturDispatcher(IOptions<LeifturOptions> options, IHttpClientFactory factory, ILogger<LeifturDispatcher> logger)
    {
        _options = options.Value.Dispatching;
        _factory = factory;
        _logger = logger;
        _queue = Channel.CreateBounded<LeifturWork>(new BoundedChannelOptions(_options.MaxQueueSize)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
        });
    }

    public LeifturSubmission Enqueue(string store, LeifturConnection connection, ShopEvent shopEvent)
    {
        string id = Guid.NewGuid().ToString("N");
        var completion = new TaskCompletionSource<LeifturDeliveryResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        return _queue.Writer.TryWrite(new(store, connection, shopEvent, id, completion))
            ? new(LeifturSubmissionStatus.Queued, id, completion.Task)
            : new(LeifturSubmissionStatus.QueueFull, id);
    }

    [SuppressMessage("Design", "CA1031", Justification = "Unexpected worker failures complete the submission as unknown without terminating the checkout host.")]
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var work in _queue.Reader.ReadAllAsync(stoppingToken).ConfigureAwait(false))
            {
                try
                {
                    var result = await DeliverAsync(work, stoppingToken).ConfigureAwait(false);
                    work.Completion.TrySetResult(result);
                    if (result.Status != LeifturDeliveryStatus.Accepted)
                        _logger.LogWarning("Leiftur event {CorrelationId} for store {StoreAlias} ended with {Status} (HTTP {HttpStatus})",
                            work.CorrelationId, work.StoreAlias, result.Status, result.HttpStatus);
                }
                catch (Exception ex)
                {
                    work.Completion.TrySetResult(new(LeifturDeliveryStatus.Unknown));
                    _logger.LogError("Leiftur event {CorrelationId} for store {StoreAlias} failed unexpectedly ({ErrorType})",
                        work.CorrelationId, work.StoreAlias, ex.GetType().Name);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        finally
        {
            _queue.Writer.TryComplete();
            while (_queue.Reader.TryRead(out var pending))
                pending.Completion.TrySetResult(new(LeifturDeliveryStatus.Cancelled));
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _queue.Writer.TryComplete();
        return base.StopAsync(cancellationToken);
    }

    private async Task<LeifturDeliveryResult> DeliverAsync(LeifturWork work, CancellationToken ct)
    {
        for (int attempt = 1; ; attempt++)
        {
            int? status = null;
            try
            {
                using var client = _factory.CreateClient(HttpClientName);
                await new ShopEventSender(client).SendAsync(work.Connection.Url, work.Connection.Secret, work.Event, ct).ConfigureAwait(false);
                return new(LeifturDeliveryStatus.Accepted);
            }
            catch (LeifturApiException ex)
            {
                // Leiftur takes the same event twice without harm, so anything that may pass is tried again.
                // A wrong secret or a missing connection will not pass by waiting.
                status = (int)ex.StatusCode;
                bool retryable = ex.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout || status >= 500;
                if (!retryable) return new(LeifturDeliveryStatus.Failed, status);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return new(LeifturDeliveryStatus.Cancelled);
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
            {
            }
            if (attempt >= _options.MaxAttempts) return new(LeifturDeliveryStatus.Unknown, status);
            var delay = TimeSpan.FromSeconds(Math.Min(_options.MaxRetryDelaySeconds,
                _options.InitialRetryDelaySeconds * Math.Pow(2, attempt - 1)));
            try { await Task.Delay(delay, ct).ConfigureAwait(false); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return new(LeifturDeliveryStatus.Cancelled);
            }
        }
    }
}
