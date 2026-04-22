using System.Threading.Channels;

namespace Faruq.Core.Eventing;

public class EventAggregator : IDisposable
{
    private readonly Channel<MonitorEvent> _channel;
    private readonly List<Subscription> _subscriptions = [];
    private readonly TimeSpan _batchWindow;
    private readonly CancellationTokenSource _cts = new();
    private readonly object _lock = new();
    private Task? _processingTask;

    public EventAggregator(TimeSpan? batchWindow = null)
    {
        _batchWindow = batchWindow ?? TimeSpan.FromMilliseconds(100);
        _channel = Channel.CreateUnbounded<MonitorEvent>(new UnboundedChannelOptions { SingleReader = true });
        _processingTask = Task.Run(ProcessLoop);
    }

    public void Publish(MonitorEvent evt)
    {
        _channel.Writer.TryWrite(evt);
    }

    public IDisposable Subscribe(Action<MonitorEvent> handler)
    {
        var sub = new Subscription(handler, null);
        lock (_lock) { _subscriptions.Add(sub); }
        return sub;
    }

    public IDisposable Subscribe(string eventType, Action<MonitorEvent> handler)
    {
        var filter = new EventFilter { EventTypes = [eventType] };
        var sub = new Subscription(handler, filter);
        lock (_lock) { _subscriptions.Add(sub); }
        return sub;
    }

    public IDisposable Subscribe(EventFilter filter, Action<MonitorEvent> handler)
    {
        var sub = new Subscription(handler, filter);
        lock (_lock) { _subscriptions.Add(sub); }
        return sub;
    }

    private async Task ProcessLoop()
    {
        var reader = _channel.Reader;
        var batch = new List<MonitorEvent>();

        try
        {
            while (!_cts.IsCancellationRequested)
            {
                batch.Clear();
                try
                {
                    await reader.WaitToReadAsync(_cts.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) { break; }

                while (reader.TryRead(out var evt))
                {
                    batch.Add(evt);
                }

                if (batch.Count > 0)
                {
                    try { await Task.Delay(_batchWindow, _cts.Token); } catch (OperationCanceledException) { break; }
                    while (reader.TryRead(out var additional))
                    {
                        batch.Add(additional);
                    }

                    Dispatch(batch);
                }
            }
        }
        catch (OperationCanceledException) { }
    }

    private void Dispatch(List<MonitorEvent> events)
    {
        List<Subscription> snapshot;
        lock (_lock) { snapshot = _subscriptions.ToList(); }

        foreach (var evt in events)
        {
            foreach (var sub in snapshot)
            {
                if (sub.Filter is null || sub.Filter.Matches(evt))
                {
                    try { sub.Handler(evt); }
                    catch { }
                }
            }
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _channel.Writer.Complete();
        _processingTask?.Wait(TimeSpan.FromSeconds(5));
        _cts.Dispose();
    }

    private sealed class Subscription(Action<MonitorEvent> handler, EventFilter? filter) : IDisposable
    {
        public Action<MonitorEvent> Handler { get; } = handler;
        public EventFilter? Filter { get; } = filter;

        public void Dispose()
        {
        }
    }
}