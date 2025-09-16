using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using CustomerService.Application.Events;

namespace CustomerService.Application.Services;

public interface IEventConsumerService : IHostedService
{
}

public class EventConsumerService : IEventConsumerService
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ILogger<EventConsumerService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly string _queueName = "customer.events";

    public EventConsumerService(
        IConnectionFactory connectionFactory,
        ILogger<EventConsumerService> logger,
        IServiceProvider serviceProvider)
    {
        _connection = connectionFactory.CreateConnection();
        _channel = _connection.CreateModel();
        _logger = logger;
        _serviceProvider = serviceProvider;
        
        SetupQueue();
    }

    private void SetupQueue()
    {
        _channel.QueueDeclare(
            queue: _queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        _channel.ExchangeDeclare(
            exchange: "bank.events",
            type: ExchangeType.Topic,
            durable: true);

        _channel.QueueBind(
            queue: _queueName,
            exchange: "bank.events",
            routingKey: "customer.*");

        _channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting Customer Event Consumer Service");

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            var routingKey = ea.RoutingKey;

            try
            {
                _logger.LogInformation("Received event: {RoutingKey} - {Message}", routingKey, message);
                
                await ProcessEventAsync(routingKey, message);
                
                _channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
                _logger.LogInformation("Successfully processed event: {RoutingKey}", routingKey);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing event: {RoutingKey} - {Message}", routingKey, message);
                
                _channel.BasicNack(deliveryTag: ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        _channel.BasicConsume(
            queue: _queueName,
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation("Customer Event Consumer Service started successfully");
    }

    private async Task ProcessEventAsync(string routingKey, string message)
    {
        using var scope = _serviceProvider.CreateScope();
        
        switch (routingKey)
        {
            case "customer.created":
                await HandleCustomerCreatedEventAsync(message, scope);
                break;
            case "customer.updated":
                await HandleCustomerUpdatedEventAsync(message, scope);
                break;
            case "customer.deleted":
                await HandleCustomerDeletedEventAsync(message, scope);
                break;
            case "transaction.created":
                await HandleTransactionCreatedEventAsync(message, scope);
                break;
            case "document.uploaded":
                await HandleDocumentUploadedEventAsync(message, scope);
                break;
            default:
                _logger.LogWarning("Unknown event type: {RoutingKey}", routingKey);
                break;
        }
    }

    private async Task HandleCustomerCreatedEventAsync(string message, IServiceScope scope)
    {
        try
        {
            var eventData = JsonSerializer.Deserialize<CustomerCreatedEvent>(message);
            if (eventData != null)
            {
                _logger.LogInformation("Processing customer created event for customer {CustomerId}", eventData.CustomerId);
                
                var cacheService = scope.ServiceProvider.GetRequiredService<ICacheService>();
                await cacheService.RemoveByPatternAsync($"customer:summary:{eventData.CustomerId}");
                await cacheService.RemoveByPatternAsync("customer:list:*");
                
                _logger.LogInformation("Customer created event processed successfully for customer {CustomerId}", eventData.CustomerId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling customer created event: {Message}", message);
            throw;
        }
    }

    private async Task HandleCustomerUpdatedEventAsync(string message, IServiceScope scope)
    {
        try
        {
            var eventData = JsonSerializer.Deserialize<CustomerUpdatedEvent>(message);
            if (eventData != null)
            {
                _logger.LogInformation("Processing customer updated event for customer {CustomerId}", eventData.CustomerId);
                
                var cacheService = scope.ServiceProvider.GetRequiredService<ICacheService>();
                await cacheService.RemoveByPatternAsync($"customer:summary:{eventData.CustomerId}");
                await cacheService.RemoveByPatternAsync("customer:list:*");
                
                _logger.LogInformation("Customer updated event processed successfully for customer {CustomerId}", eventData.CustomerId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling customer updated event: {Message}", message);
            throw;
        }
    }

    private async Task HandleCustomerDeletedEventAsync(string message, IServiceScope scope)
    {
        try
        {
            var eventData = JsonSerializer.Deserialize<CustomerDeletedEvent>(message);
            if (eventData != null)
            {
                _logger.LogInformation("Processing customer deleted event for customer {CustomerId}", eventData.CustomerId);
                
                var cacheService = scope.ServiceProvider.GetRequiredService<ICacheService>();
                await cacheService.RemoveByPatternAsync($"customer:summary:{eventData.CustomerId}");
                await cacheService.RemoveByPatternAsync("customer:list:*");
                
                _logger.LogInformation("Customer deleted event processed successfully for customer {CustomerId}", eventData.CustomerId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling customer deleted event: {Message}", message);
            throw;
        }
    }

    private async Task HandleTransactionCreatedEventAsync(string message, IServiceScope scope)
    {
        try
        {
            var eventData = JsonSerializer.Deserialize<TransactionCreatedEvent>(message);
            if (eventData != null)
            {
                _logger.LogInformation("Processing transaction created event for customer {CustomerId}", eventData.CustomerId);
                
                var cacheService = scope.ServiceProvider.GetRequiredService<ICacheService>();
                await cacheService.RemoveByPatternAsync($"customer:summary:{eventData.CustomerId}");
                await cacheService.RemoveByPatternAsync($"transactions:recent:{eventData.CustomerId}:*");
                
                _logger.LogInformation("Transaction created event processed successfully for customer {CustomerId}", eventData.CustomerId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling transaction created event: {Message}", message);
            throw;
        }
    }

    private async Task HandleDocumentUploadedEventAsync(string message, IServiceScope scope)
    {
        try
        {
            var eventData = JsonSerializer.Deserialize<DocumentUploadedEvent>(message);
            if (eventData != null)
            {
                _logger.LogInformation("Processing document uploaded event for customer {CustomerId}", eventData.CustomerId);
                
                var cacheService = scope.ServiceProvider.GetRequiredService<ICacheService>();
                await cacheService.RemoveByPatternAsync($"customer:summary:{eventData.CustomerId}");
                await cacheService.RemoveByPatternAsync($"documents:customer:{eventData.CustomerId}:*");
                
                _logger.LogInformation("Document uploaded event processed successfully for customer {CustomerId}", eventData.CustomerId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling document uploaded event: {Message}", message);
            throw;
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping Customer Event Consumer Service");
        
        _channel?.Close();
        _connection?.Close();
        
        _logger.LogInformation("Customer Event Consumer Service stopped");
    }
}

