namespace Society_Management.Services;

/// <summary>
/// Interface for sending dead-letter messages to Service Bus
/// This abstraction allows the SyncRetryService to work without Azure.Messaging.ServiceBus package
/// when Service Bus is not needed.
/// </summary>
public interface IServiceBusDeadLetterSender
{
    /// <summary>
    /// Send a message to the dead-letter queue
    /// </summary>
    /// <param name="messageId">Unique message ID</param>
    /// <param name="subject">Message subject</param>
    /// <param name="payload">Message payload (will be serialized to JSON)</param>
    /// <returns>Result indicating success/failure</returns>
    Task<ServiceBusMessageResult> SendMessageAsync(string messageId, string subject, object payload);

    /// <summary>
    /// Check if the Service Bus connection is healthy
    /// </summary>
    Task<bool> IsHealthyAsync();
}

/// <summary>
/// Result of sending a Service Bus message
/// </summary>
public class ServiceBusMessageResult
{
    public bool Success { get; set; }
    public string? MessageId { get; set; }
    public string? Error { get; set; }

    public static ServiceBusMessageResult Succeeded(string messageId) => new()
    {
        Success = true,
        MessageId = messageId
    };

    public static ServiceBusMessageResult Failed(string error) => new()
    {
        Success = false,
        Error = error
    };
}

// NOTE: To enable Azure Service Bus integration, add the Azure.Messaging.ServiceBus NuGet package
// and implement the following class:
//
// public class AzureServiceBusDeadLetterSender : IServiceBusDeadLetterSender
// {
//     private readonly ServiceBusClient _client;
//     private readonly ServiceBusSender _sender;
//     private readonly ILogger<AzureServiceBusDeadLetterSender> _logger;
//
//     public AzureServiceBusDeadLetterSender(
//         string connectionString,
//         string queueName,
//         ILogger<AzureServiceBusDeadLetterSender> logger)
//     {
//         _client = new ServiceBusClient(connectionString);
//         _sender = _client.CreateSender(queueName);
//         _logger = logger;
//     }
//
//     public async Task<ServiceBusMessageResult> SendMessageAsync(string messageId, string subject, object payload)
//     {
//         try
//         {
//             var message = new ServiceBusMessage(JsonSerializer.Serialize(payload))
//             {
//                 MessageId = messageId,
//                 Subject = subject,
//                 ContentType = "application/json"
//             };
//
//             await _sender.SendMessageAsync(message);
//             return ServiceBusMessageResult.Succeeded(messageId);
//         }
//         catch (Exception ex)
//         {
//             _logger.LogError(ex, "Failed to send message to Service Bus");
//             return ServiceBusMessageResult.Failed(ex.Message);
//         }
//     }
//
//     public async Task<bool> IsHealthyAsync()
//     {
//         // Simple health check by trying to get queue properties
//         return true;
//     }
// }
//
// Then register in Program.cs:
// if (settings.EnableServiceBusDeadLetter)
// {
//     builder.Services.AddSingleton<IServiceBusDeadLetterSender>(sp =>
//         new AzureServiceBusDeadLetterSender(
//             settings.ServiceBusConnectionString,
//             settings.DeadLetterQueueName,
//             sp.GetRequiredService<ILogger<AzureServiceBusDeadLetterSender>>()));
// }
