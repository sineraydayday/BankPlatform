# Fault Tolerance and Scalability Design

## Overview
This document outlines comprehensive fault tolerance and scalability solutions for the Bank Platform, ensuring high availability, reliability, and performance under various load conditions.

## 1. Fault Tolerance Strategies

### 1.1 Retry Mechanisms

#### Exponential Backoff with Jitter
```csharp
// Polly retry policy configuration
public class RetryPolicyConfiguration
{
    public static AsyncPolicy<T> CreateRetryPolicy<T>()
    {
        return Policy<T>
            .Handle<OracleException>(ex => IsRetryableException(ex))
            .Or<HttpRequestException>()
            .Or<TimeoutException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: (retryAttempt, context) =>
                {
                    var baseDelay = TimeSpan.FromSeconds(Math.Pow(2, retryAttempt));
                    var jitter = TimeSpan.FromMilliseconds(Random.Shared.Next(0, 1000));
                    return baseDelay + jitter;
                },
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    _logger.LogWarning("Retry {RetryCount} after {Delay}ms due to {Exception}",
                        retryCount, timespan.TotalMilliseconds, outcome.Exception?.Message);
                }
            );
    }

    private static bool IsRetryableException(OracleException ex)
    {
        return ex.Number switch
        {
            12571 => true, // TNS:lost contact
            4068 => true,  // TNS:timeout occurred
            12541 => true, // TNS:no listener
            _ => false
        };
    }
}
```

#### Circuit Breaker Pattern
```csharp
public class CircuitBreakerConfiguration
{
    public static AsyncCircuitBreakerPolicy CreateCircuitBreakerPolicy()
    {
        return Policy
            .Handle<OracleException>()
            .Or<HttpRequestException>()
            .CircuitBreakerAsync(
                exceptionsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromMinutes(1),
                onBreak: (exception, duration) =>
                {
                    _logger.LogError("Circuit breaker opened for {Duration} due to {Exception}",
                        duration, exception.Message);
                },
                onReset: () =>
                {
                    _logger.LogInformation("Circuit breaker reset");
                },
                onHalfOpen: () =>
                {
                    _logger.LogWarning("Circuit breaker half-open");
                }
            );
    }
}
```

### 1.2 Error Handling Strategies

#### Global Exception Handling
```csharp
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";
        
        var response = exception switch
        {
            ValidationException => new ErrorResponse
            {
                StatusCode = 400,
                Message = "Validation failed",
                Details = ((ValidationException)exception).Errors
            },
            OracleException => new ErrorResponse
            {
                StatusCode = 503,
                Message = "Database temporarily unavailable"
            },
            TimeoutException => new ErrorResponse
            {
                StatusCode = 504,
                Message = "Request timeout"
            },
            _ => new ErrorResponse
            {
                StatusCode = 500,
                Message = "Internal server error"
            }
        };

        context.Response.StatusCode = response.StatusCode;
        await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}
```

#### Graceful Degradation
```csharp
public class GracefulDegradationService
{
    private readonly ICacheService _cache;
    private readonly IDatabaseService _database;
    private readonly ILogger<GracefulDegradationService> _logger;

    public async Task<CustomerData> GetCustomerDataAsync(Guid customerId)
    {
        try
        {
            // Try database first
            return await _database.GetCustomerAsync(customerId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Database unavailable, falling back to cache");
            
            // Fallback to cache
            var cachedData = await _cache.GetAsync<CustomerData>($"customer:{customerId}");
            if (cachedData != null)
            {
                return cachedData;
            }
            
            // Final fallback - return minimal data
            return new CustomerData
            {
                Id = customerId,
                Status = "Service temporarily unavailable",
                LastUpdated = DateTime.UtcNow
            };
        }
    }
}
```

### 1.3 Health Checks and Monitoring

#### Comprehensive Health Checks
```csharp
public class HealthCheckService : IHealthCheck
{
    private readonly IDbConnection _dbConnection;
    private readonly IConnectionMultiplexer _redis;
    private readonly IConnectionFactory _rabbitFactory;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, 
        CancellationToken cancellationToken = default)
    {
        var healthData = new Dictionary<string, object>();
        var isHealthy = true;

        // Database health check
        try
        {
            await _dbConnection.QueryAsync("SELECT 1 FROM DUAL");
            healthData["database"] = "healthy";
        }
        catch (Exception ex)
        {
            healthData["database"] = $"unhealthy: {ex.Message}";
            isHealthy = false;
        }

        // Redis health check
        try
        {
            var redisDb = _redis.GetDatabase();
            await redisDb.PingAsync();
            healthData["redis"] = "healthy";
        }
        catch (Exception ex)
        {
            healthData["redis"] = $"unhealthy: {ex.Message}";
            isHealthy = false;
        }

        // RabbitMQ health check
        try
        {
            using var connection = _rabbitFactory.CreateConnection();
            using var channel = connection.CreateModel();
            healthData["rabbitmq"] = "healthy";
        }
        catch (Exception ex)
        {
            healthData["rabbitmq"] = $"unhealthy: {ex.Message}";
            isHealthy = false;
        }

        return isHealthy 
            ? HealthCheckResult.Healthy("All services healthy", healthData)
            : HealthCheckResult.Unhealthy("Some services unhealthy", null, healthData);
    }
}
```

#### Application Insights Integration
```csharp
public class TelemetryConfiguration
{
    public static void ConfigureTelemetry(IServiceCollection services, IConfiguration configuration)
    {
        services.AddApplicationInsightsTelemetry(configuration);
        
        services.AddSingleton<ITelemetryInitializer, CustomTelemetryInitializer>();
        
        services.Configure<TelemetryConfiguration>(config =>
        {
            config.ConnectionString = configuration["ApplicationInsights:ConnectionString"];
        });
    }
}

public class CustomTelemetryInitializer : ITelemetryInitializer
{
    public void Initialize(ITelemetry telemetry)
    {
        telemetry.Context.Cloud.RoleName = Environment.GetEnvironmentVariable("SERVICE_NAME");
        telemetry.Context.Cloud.RoleInstance = Environment.MachineName;
    }
}
```

## 2. Scalability Solutions

### 2.1 Horizontal Scaling for .NET Services

#### Load Balancer Configuration
```yaml
# docker-compose.yml
version: '3.8'
services:
  nginx:
    image: nginx:alpine
    ports:
      - "80:80"
      - "443:443"
    volumes:
      - ./nginx.conf:/etc/nginx/nginx.conf
    depends_on:
      - customer-service-1
      - customer-service-2
      - customer-service-3

  customer-service-1:
    build: ./CustomerService.API
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - SERVICE_INSTANCE=1
    deploy:
      replicas: 1
      resources:
        limits:
          memory: 512M
        reservations:
          memory: 256M

  customer-service-2:
    build: ./CustomerService.API
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - SERVICE_INSTANCE=2
    deploy:
      replicas: 1
      resources:
        limits:
          memory: 512M
        reservations:
          memory: 256M

  customer-service-3:
    build: ./CustomerService.API
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - SERVICE_INSTANCE=3
    deploy:
      replicas: 1
      resources:
        limits:
          memory: 512M
        reservations:
          memory: 256M
```

#### Nginx Load Balancer Configuration
```nginx
upstream customer_service {
    least_conn;
    server customer-service-1:8080 max_fails=3 fail_timeout=30s;
    server customer-service-2:8080 max_fails=3 fail_timeout=30s;
    server customer-service-3:8080 max_fails=3 fail_timeout=30s;
}

upstream transaction_service {
    least_conn;
    server transaction-service-1:8080 max_fails=3 fail_timeout=30s;
    server transaction-service-2:8080 max_fails=3 fail_timeout=30s;
    server transaction-service-3:8080 max_fails=3 fail_timeout=30s;
}

server {
    listen 80;
    
    location /api/customers/ {
        proxy_pass http://customer_service;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_connect_timeout 30s;
        proxy_send_timeout 30s;
        proxy_read_timeout 30s;
    }
    
    location /api/transactions/ {
        proxy_pass http://transaction_service;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_connect_timeout 30s;
        proxy_send_timeout 30s;
        proxy_read_timeout 30s;
    }
}
```

### 2.2 Redis Clustering for Large Workloads

#### Redis Cluster Configuration
```yaml
# redis-cluster.yml
version: '3.8'
services:
  redis-node-1:
    image: redis:7-alpine
    command: redis-server --port 7000 --cluster-enabled yes --cluster-config-file nodes.conf --cluster-node-timeout 5000 --appendonly yes
    ports:
      - "7000:7000"
    volumes:
      - redis-data-1:/data

  redis-node-2:
    image: redis:7-alpine
    command: redis-server --port 7001 --cluster-enabled yes --cluster-config-file nodes.conf --cluster-node-timeout 5000 --appendonly yes
    ports:
      - "7001:7001"
    volumes:
      - redis-data-2:/data

  redis-node-3:
    image: redis:7-alpine
    command: redis-server --port 7002 --cluster-enabled yes --cluster-config-file nodes.conf --cluster-node-timeout 5000 --appendonly yes
    ports:
      - "7002:7002"
    volumes:
      - redis-data-3:/data

  redis-node-4:
    image: redis:7-alpine
    command: redis-server --port 7003 --cluster-enabled yes --cluster-config-file nodes.conf --cluster-node-timeout 5000 --appendonly yes
    ports:
      - "7003:7003"
    volumes:
      - redis-data-4:/data

  redis-node-5:
    image: redis:7-alpine
    command: redis-server --port 7004 --cluster-enabled yes --cluster-config-file nodes.conf --cluster-node-timeout 5000 --appendonly yes
    ports:
      - "7004:7004"
    volumes:
      - redis-data-5:/data

  redis-node-6:
    image: redis:7-alpine
    command: redis-server --port 7005 --cluster-enabled yes --cluster-config-file nodes.conf --cluster-node-timeout 5000 --appendonly yes
    ports:
      - "7005:7005"
    volumes:
      - redis-data-6:/data

volumes:
  redis-data-1:
  redis-data-2:
  redis-data-3:
  redis-data-4:
  redis-data-5:
  redis-data-6:
```

#### Redis Cluster Client Configuration
```csharp
public class RedisClusterConfiguration
{
    public static IConnectionMultiplexer CreateClusterConnection()
    {
        var configuration = new ConfigurationOptions
        {
            EndPoints = {
                "redis-node-1:7000",
                "redis-node-2:7001",
                "redis-node-3:7002",
                "redis-node-4:7003",
                "redis-node-5:7004",
                "redis-node-6:7005"
            },
            AbortOnConnectFail = false,
            ConnectRetry = 3,
            ConnectTimeout = 5000,
            SyncTimeout = 5000,
            AsyncTimeout = 5000,
            KeepAlive = 60,
            ReconnectRetryPolicy = new ExponentialRetry(1000, 10000),
            ClientName = "BankPlatform"
        };

        return ConnectionMultiplexer.Connect(configuration);
    }
}
```

### 2.3 RabbitMQ Scaling for High-Throughput Event Handling

#### RabbitMQ Cluster Configuration
```yaml
# rabbitmq-cluster.yml
version: '3.8'
services:
  rabbitmq-1:
    image: rabbitmq:3-management
    hostname: rabbitmq-1
    environment:
      - RABBITMQ_ERLANG_COOKIE=SWQOKODSQALRPCLNMEQG
      - RABBITMQ_DEFAULT_USER=admin
      - RABBITMQ_DEFAULT_PASS=admin123
    ports:
      - "5672:5672"
      - "15672:15672"
    volumes:
      - rabbitmq-data-1:/var/lib/rabbitmq

  rabbitmq-2:
    image: rabbitmq:3-management
    hostname: rabbitmq-2
    environment:
      - RABBITMQ_ERLANG_COOKIE=SWQOKODSQALRPCLNMEQG
      - RABBITMQ_DEFAULT_USER=admin
      - RABBITMQ_DEFAULT_PASS=admin123
    ports:
      - "5673:5672"
      - "15673:15672"
    volumes:
      - rabbitmq-data-2:/var/lib/rabbitmq
    depends_on:
      - rabbitmq-1

  rabbitmq-3:
    image: rabbitmq:3-management
    hostname: rabbitmq-3
    environment:
      - RABBITMQ_ERLANG_COOKIE=SWQOKODSQALRPCLNMEQG
      - RABBITMQ_DEFAULT_USER=admin
      - RABBITMQ_DEFAULT_PASS=admin123
    ports:
      - "5674:5672"
      - "15674:15672"
    volumes:
      - rabbitmq-data-3:/var/lib/rabbitmq
    depends_on:
      - rabbitmq-1

volumes:
  rabbitmq-data-1:
  rabbitmq-data-2:
  rabbitmq-data-3:
```

#### High-Performance Message Publishing
```csharp
public class HighPerformanceMessagePublisher
{
    private readonly IConnectionFactory _connectionFactory;
    private readonly ILogger<HighPerformanceMessagePublisher> _logger;
    private readonly SemaphoreSlim _semaphore;

    public HighPerformanceMessagePublisher(IConnectionFactory connectionFactory, ILogger<HighPerformanceMessagePublisher> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
        _semaphore = new SemaphoreSlim(Environment.ProcessorCount * 2);
    }

    public async Task PublishBatchAsync<T>(IEnumerable<T> messages, string queueName)
    {
        var tasks = messages.Select(message => PublishAsync(message, queueName));
        await Task.WhenAll(tasks);
    }

    private async Task PublishAsync<T>(T message, string queueName)
    {
        await _semaphore.WaitAsync();
        try
        {
            using var connection = _connectionFactory.CreateConnection();
            using var channel = connection.CreateModel();
            
            channel.QueueDeclare(queueName, durable: true, exclusive: false, autoDelete: false);
            
            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.MessageId = Guid.NewGuid().ToString();
            
            channel.BasicPublish("", queueName, properties, body);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish message to queue {QueueName}", queueName);
            throw;
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
```

## 3. Monitoring and Alerting

### 3.1 Comprehensive Monitoring Setup

#### Prometheus Configuration
```yaml
# prometheus.yml
global:
  scrape_interval: 15s
  evaluation_interval: 15s

rule_files:
  - "bank_platform_rules.yml"

scrape_configs:
  - job_name: 'customer-service'
    static_configs:
      - targets: ['customer-service-1:8080', 'customer-service-2:8080', 'customer-service-3:8080']
    metrics_path: '/metrics'
    scrape_interval: 5s

  - job_name: 'transaction-service'
    static_configs:
      - targets: ['transaction-service-1:8080', 'transaction-service-2:8080', 'transaction-service-3:8080']
    metrics_path: '/metrics'
    scrape_interval: 5s

  - job_name: 'document-service'
    static_configs:
      - targets: ['document-service-1:8080', 'document-service-2:8080', 'document-service-3:8080']
    metrics_path: '/metrics'
    scrape_interval: 5s

  - job_name: 'oracle-database'
    static_configs:
      - targets: ['oracle-exporter:9161']
    scrape_interval: 30s

  - job_name: 'redis'
    static_configs:
      - targets: ['redis-exporter:9121']
    scrape_interval: 30s

  - job_name: 'rabbitmq'
    static_configs:
      - targets: ['rabbitmq-exporter:9419']
    scrape_interval: 30s
```

#### Custom Metrics Collection
```csharp
public class CustomMetricsService
{
    private readonly Counter _transactionCounter;
    private readonly Histogram _transactionDuration;
    private readonly Gauge _activeConnections;
    private readonly Counter _errorCounter;

    public CustomMetricsService()
    {
        _transactionCounter = Metrics.CreateCounter("bank_transactions_total", "Total number of transactions", "type", "status");
        _transactionDuration = Metrics.CreateHistogram("bank_transaction_duration_seconds", "Transaction processing duration");
        _activeConnections = Metrics.CreateGauge("bank_active_connections", "Number of active database connections");
        _errorCounter = Metrics.CreateCounter("bank_errors_total", "Total number of errors", "service", "error_type");
    }

    public void RecordTransaction(string type, string status)
    {
        _transactionCounter.WithLabels(type, status).Inc();
    }

    public void RecordTransactionDuration(double duration)
    {
        _transactionDuration.Observe(duration);
    }

    public void SetActiveConnections(int count)
    {
        _activeConnections.Set(count);
    }

    public void RecordError(string service, string errorType)
    {
        _errorCounter.WithLabels(service, errorType).Inc();
    }
}
```

### 3.2 Alerting Rules

#### Grafana Alert Rules
```yaml
# bank_platform_rules.yml
groups:
  - name: bank_platform_alerts
    rules:
      - alert: HighErrorRate
        expr: rate(bank_errors_total[5m]) > 0.1
        for: 2m
        labels:
          severity: critical
        annotations:
          summary: "High error rate detected"
          description: "Error rate is {{ $value }} errors per second"

      - alert: DatabaseConnectionFailure
        expr: bank_active_connections == 0
        for: 1m
        labels:
          severity: critical
        annotations:
          summary: "Database connection failure"
          description: "No active database connections"

      - alert: HighTransactionLatency
        expr: histogram_quantile(0.95, rate(bank_transaction_duration_seconds_bucket[5m])) > 2
        for: 3m
        labels:
          severity: warning
        annotations:
          summary: "High transaction latency"
          description: "95th percentile latency is {{ $value }} seconds"

      - alert: ServiceDown
        expr: up == 0
        for: 1m
        labels:
          severity: critical
        annotations:
          summary: "Service is down"
          description: "Service {{ $labels.instance }} is down"
```

## 4. Performance Optimization

### 4.1 Database Connection Pooling
```csharp
public class DatabaseConnectionPool
{
    private readonly SemaphoreSlim _semaphore;
    private readonly Queue<IDbConnection> _connections;
    private readonly string _connectionString;
    private readonly int _maxPoolSize;

    public DatabaseConnectionPool(string connectionString, int maxPoolSize = 100)
    {
        _connectionString = connectionString;
        _maxPoolSize = maxPoolSize;
        _semaphore = new SemaphoreSlim(maxPoolSize, maxPoolSize);
        _connections = new Queue<IDbConnection>();
        
        // Pre-create connections
        for (int i = 0; i < maxPoolSize; i++)
        {
            var connection = new OracleConnection(_connectionString);
            _connections.Enqueue(connection);
        }
    }

    public async Task<IDbConnection> GetConnectionAsync()
    {
        await _semaphore.WaitAsync();
        
        lock (_connections)
        {
            if (_connections.Count > 0)
            {
                return _connections.Dequeue();
            }
        }
        
        // Create new connection if pool is empty
        return new OracleConnection(_connectionString);
    }

    public void ReturnConnection(IDbConnection connection)
    {
        if (connection.State == ConnectionState.Open)
        {
            lock (_connections)
            {
                if (_connections.Count < _maxPoolSize)
                {
                    _connections.Enqueue(connection);
                    _semaphore.Release();
                    return;
                }
            }
        }
        
        connection.Dispose();
        _semaphore.Release();
    }
}
```

### 4.2 Caching Strategies
```csharp
public class MultiLevelCacheService
{
    private readonly IMemoryCache _memoryCache;
    private readonly IDatabase _redis;
    private readonly ILogger<MultiLevelCacheService> _logger;

    public async Task<T> GetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null)
    {
        // Level 1: Memory cache
        if (_memoryCache.TryGetValue(key, out T cachedValue))
        {
            return cachedValue;
        }

        // Level 2: Redis cache
        try
        {
            var redisValue = await _redis.StringGetAsync(key);
            if (redisValue.HasValue)
            {
                var deserializedValue = JsonSerializer.Deserialize<T>(redisValue);
                _memoryCache.Set(key, deserializedValue, TimeSpan.FromMinutes(5));
                return deserializedValue;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache miss for key {Key}", key);
        }

        // Level 3: Database/Factory
        var value = await factory();
        
        // Cache in both levels
        _memoryCache.Set(key, value, TimeSpan.FromMinutes(5));
        try
        {
            await _redis.StringSetAsync(key, JsonSerializer.Serialize(value), expiration ?? TimeSpan.FromHours(1));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cache in Redis for key {Key}", key);
        }

        return value;
    }
}
```

This comprehensive fault tolerance and scalability design ensures the Bank Platform can handle high loads, recover from failures, and maintain optimal performance under various conditions. The implementation includes retry mechanisms, circuit breakers, health checks, horizontal scaling, clustering, and comprehensive monitoring.
