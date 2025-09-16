using AutoMapper;
using TransactionService.Application.DTOs.Requests;
using TransactionService.Application.DTOs.Responses;
using TransactionService.Core.Entities;
using Transaction = TransactionService.Core.Entities.Transaction;
using TransactionService.Core.Interfaces;
using TransactionService.Core.Events;
using RabbitMQ.Client;
using System.Text.Json;
using System.Text;
using StackExchange.Redis;
using Polly;
using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Logging;
using TransactionService.Application.Interfaces;
using Polly.CircuitBreaker;
using RabbitMQ.Client.Exceptions;
using FluentValidation;
using System.Transactions;

namespace TransactionService.Application.Services;

public class TransactionService : ITransactionService
{
    private readonly ITransactionRepository _repository;
    private readonly IMapper _mapper;
    private readonly IConnectionFactory _rabbitFactory;
    private readonly IDatabase _redis;
    private readonly ILogger<TransactionService> _logger;
    private readonly IValidator<CreateTransactionDto> _validator;
    private readonly AsyncPolicy _oracleRetryPolicy;
    private readonly AsyncCircuitBreakerPolicy _oracleCircuitBreaker;
    private readonly AsyncPolicy _rabbitRetryPolicy;

    public TransactionService(
        ITransactionRepository repository,
        IMapper mapper,
        IConnectionFactory rabbitFactory,
        IConnectionMultiplexer redis,
        ILogger<TransactionService> logger,
        IValidator<CreateTransactionDto> validator)
    {
        _repository = repository;
        _mapper = mapper;
        _rabbitFactory = rabbitFactory;
        _redis = redis.GetDatabase();
        _logger = logger;
        _validator = validator;

        _oracleRetryPolicy = Policy
            .Handle<OracleException>(ex => ex.Number is 12571 or 4068)
            .WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
                (exception, timeSpan, attempt, context) =>
                    _logger.LogWarning("Retry {Attempt} after {TimeSpan} due to {Exception}", attempt, timeSpan, exception.Message));

        _oracleCircuitBreaker = Policy
            .Handle<OracleException>()
            .CircuitBreakerAsync(5, TimeSpan.FromMinutes(1),
                onBreak: (ex, ts) => _logger.LogError("Circuit breaker opened for {TimeSpan} due to {Exception}", ts, ex.Message),
                onReset: () => _logger.LogInformation("Circuit breaker reset"),
                onHalfOpen: () => _logger.LogWarning("Circuit breaker half-open"));

        _rabbitRetryPolicy = Policy
            .Handle<BrokerUnreachableException>()
            .Or<AlreadyClosedException>()
            .WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
                (exception, timeSpan, attempt, context) =>
                    _logger.LogWarning("RabbitMQ retry {Attempt} after {TimeSpan} due to {Exception}", attempt, timeSpan, exception.Message));
    }

    public async Task<Guid> CreateAsync(CreateTransactionDto dto)
    {
        if (dto == null)
            throw new ArgumentNullException(nameof(dto));

      
        await _validator.ValidateAndThrowAsync(dto);

        var transaction = _mapper.Map<Transaction>(dto);

        var policyWrap = Policy.WrapAsync(_oracleRetryPolicy, _oracleCircuitBreaker);
        var id = await policyWrap.ExecuteAsync(() => _repository.CreateAsync(transaction));

        var transactionEvent = new TransactionCreatedEvent
        {
            TransactionId = id,
            CustomerId = dto.CustomerId,
            Type = dto.Type,
            Amount = dto.Amount,
            CreatedAt = transaction.CreatedAt
        };

        try
        {
            await _rabbitRetryPolicy.ExecuteAsync(() =>
            {
                using var connection = _rabbitFactory.CreateConnection();
                using var channel = connection.CreateModel();
                channel.QueueDeclare("transaction.events", durable: true, exclusive: false, autoDelete: false, arguments: null);
                var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(transactionEvent));
                channel.BasicPublish("", "transaction.events", null, body);
                _logger.LogInformation("Published TransactionCreated event for ID {Id}", id);
                return Task.CompletedTask;
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish TransactionCreated event for ID {Id}", id);
        }

        try
        {
            var redisKey = $"tx:{dto.CustomerId}";
            var json = JsonSerializer.Serialize(_mapper.Map<TransactionResponseDto>(transaction));
            await _redis.SortedSetAddAsync(redisKey, json, -transaction.CreatedAt.Ticks);
            await _redis.KeyExpireAsync(redisKey, TimeSpan.FromHours(1));
            await _redis.SortedSetRemoveRangeByRankAsync(redisKey, 100, -1);
            _logger.LogInformation("Cached transaction for CustomerId {CustomerId}", dto.CustomerId);
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Failed to cache transaction for CustomerId {CustomerId}", dto.CustomerId);
        }

        return id;
    }

    public async Task<IEnumerable<TransactionResponseDto>> GetByCustomerIdAsync(Guid customerId)
    {
        List<TransactionResponseDto> result = new();

        var redisKey = $"tx:{customerId}";
        try
        {
            var cached = await _redis.SortedSetRangeByRankAsync(redisKey, 0, -1);
            if (cached.Length > 0)
            {
                foreach (var item in cached)
                {
                    var json = (string)item!;
                    if (!string.IsNullOrEmpty(json))
                    {
                        var transaction = JsonSerializer.Deserialize<TransactionResponseDto>(json);
                        if (transaction != null)
                            result.Add(transaction);
                    }
                }
                _logger.LogInformation("Retrieved {Count} transactions from Redis for CustomerId {CustomerId}", result.Count, customerId);
                if (result.Count > 0)
                    return result.OrderByDescending(t => t.CreatedAt);
            }
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Failed to access Redis for CustomerId {CustomerId}", customerId);
        }

        var policyWrap = Policy.WrapAsync(_oracleRetryPolicy, _oracleCircuitBreaker);
        var transactions = await policyWrap.ExecuteAsync(() => _repository.GetByCustomerIdAsync(customerId));
        result = _mapper.Map<List<TransactionResponseDto>>(transactions);

        try
        {
            foreach (var tx in result)
            {
                var json = JsonSerializer.Serialize(tx);
                await _redis.SortedSetAddAsync(redisKey, json, -tx.CreatedAt.Ticks);
            }
            await _redis.KeyExpireAsync(redisKey, TimeSpan.FromHours(1));
            await _redis.SortedSetRemoveRangeByRankAsync(redisKey, 100, -1);
            _logger.LogInformation("Cached {Count} transactions in Redis for CustomerId {CustomerId}", result.Count, customerId);
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Failed to cache transactions for CustomerId {CustomerId}", customerId);
        }

        return result.OrderByDescending(t => t.CreatedAt);
    }
}