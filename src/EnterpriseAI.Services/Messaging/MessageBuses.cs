using System;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Azure.Messaging.ServiceBus;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Services.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseAI.Services.Messaging
{
    /// <summary>Default bus for local runs: logs the event and keeps the last messages in memory.</summary>
    public class InMemoryMessageBus : IMessageBus
    {
        private readonly ILogger<InMemoryMessageBus> _log;
        public ConcurrentQueue<string> Published { get; } = new ConcurrentQueue<string>();

        public InMemoryMessageBus(ILogger<InMemoryMessageBus> log) { _log = log; }

        public Task PublishAsync(string topic, object message, CancellationToken ct = default)
        {
            var payload = JsonSerializer.Serialize(message);
            Published.Enqueue(topic + ": " + payload);
            while (Published.Count > 200) { string ignored; Published.TryDequeue(out ignored); }
            _log.LogInformation("Event {Topic} published: {Payload}", topic, payload);
            return Task.CompletedTask;
        }
    }

    /// <summary>Azure Service Bus publisher (topic/queue name = event topic). Enabled when ServiceBus:ConnectionString is set.</summary>
    public class ServiceBusMessageBus : IMessageBus, IAsyncDisposable
    {
        private readonly ServiceBusClient _client;
        private readonly ConcurrentDictionary<string, ServiceBusSender> _senders = new ConcurrentDictionary<string, ServiceBusSender>();

        public ServiceBusMessageBus(IOptions<ServiceBusOptions> options)
        {
            _client = new ServiceBusClient(options.Value.ConnectionString);
        }

        public async Task PublishAsync(string topic, object message, CancellationToken ct = default)
        {
            var sender = _senders.GetOrAdd(topic, t => _client.CreateSender(t));
            var msg = new ServiceBusMessage(JsonSerializer.Serialize(message)) { ContentType = "application/json", Subject = topic };
            await sender.SendMessageAsync(msg, ct);
        }

        public async ValueTask DisposeAsync()
        {
            foreach (var s in _senders.Values) await s.DisposeAsync();
            await _client.DisposeAsync();
        }
    }
}
