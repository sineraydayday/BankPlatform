# Read-Optimized Entity Model for Real-Time Queries

## Overview
This document presents an advanced read-optimized entity model designed for efficient real-time queries in mobile apps, focusing on fast retrieval of recent transactions, customer data, and document information.

## 1. Read-Optimized Entity Design

### 1.1 Customer Summary Entity (Denormalized)
```csharp
public class CustomerSummary
{
    public Guid Id { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string Phone { get; set; }
    public string ImageUrl { get; set; }
    
    // Aggregated data for quick access
    public int TotalTransactions { get; set; }
    public decimal TotalTransactionAmount { get; set; }
    public DateTime LastTransactionDate { get; set; }
    public int PendingDocuments { get; set; }
    public int CompletedDocuments { get; set; }
    
    // Real-time status
    public CustomerStatus Status { get; set; }
    public DateTime LastActivityAt { get; set; }
    public string LastActivityType { get; set; }
    
    // Performance metrics
    public decimal AverageTransactionAmount { get; set; }
    public int TransactionsThisMonth { get; set; }
    public decimal MonthlyTransactionTotal { get; set; }
    
    // Indexing fields
    public string SearchVector { get; set; } // For full-text search
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public enum CustomerStatus
{
    Active,
    Inactive,
    Suspended,
    PendingVerification
}
```

### 1.2 Transaction Summary Entity (Time-Series Optimized)
```csharp
public class TransactionSummary
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; }
    public string ReferenceId { get; set; }
    
    // Denormalized customer data for quick access
    public string CustomerName { get; set; }
    public string CustomerEmail { get; set; }
    
    // Time-series partitioning fields
    public int Year { get; set; }
    public int Month { get; set; }
    public int Day { get; set; }
    public int Hour { get; set; }
    
    // Aggregated fields for analytics
    public decimal RunningBalance { get; set; }
    public int TransactionSequence { get; set; }
    
    // Search and filtering fields
    public string AmountRange { get; set; } // "0-100", "100-1000", "1000+"
    public string TimeOfDay { get; set; } // "Morning", "Afternoon", "Evening", "Night"
    public string DayOfWeek { get; set; }
    
    // Performance optimization
    public long CreatedAtTicks { get; set; } // For efficient sorting
    public string PartitionKey { get; set; } // For partitioning
}
```

### 1.3 Document Summary Entity (Status-Optimized)
```csharp
public class DocumentSummary
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string FileName { get; set; }
    public DocumentType Type { get; set; }
    public long FileSize { get; set; }
    public string FilePath { get; set; }
    public DateTime UploadedAt { get; set; }
    public string Status { get; set; }
    
    // Denormalized customer data
    public string CustomerName { get; set; }
    public string CustomerEmail { get; set; }
    
    // Processing status
    public ProcessingStatus ProcessingStatus { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string ProcessingError { get; set; }
    
    // OCR and validation results
    public bool HasOcrData { get; set; }
    public string ExtractedText { get; set; }
    public bool IsValidated { get; set; }
    public string ValidationResult { get; set; }
    
    // Time-based fields for partitioning
    public int Year { get; set; }
    public int Month { get; set; }
    public int Day { get; set; }
    
    // Search optimization
    public string SearchVector { get; set; }
    public string FileTypeCategory { get; set; } // "Image", "PDF", "Document"
    public string SizeCategory { get; set; } // "Small", "Medium", "Large"
}

public enum ProcessingStatus
{
    Pending,
    Processing,
    Completed,
    Failed,
    Skipped
}
```

## 2. Database Schema for Read Optimization

### 2.1 Customer Summary Table
```sql
CREATE TABLE CUSTOMER_SUMMARY (
    ID RAW(16) NOT NULL,
    FIRST_NAME VARCHAR2(100) NOT NULL,
    LAST_NAME VARCHAR2(100) NOT NULL,
    EMAIL VARCHAR2(255) NOT NULL,
    PHONE VARCHAR2(32),
    IMAGE_URL VARCHAR2(500),
    
    -- Aggregated data
    TOTAL_TRANSACTIONS NUMBER(10) DEFAULT 0,
    TOTAL_TRANSACTION_AMOUNT DECIMAL(18,2) DEFAULT 0,
    LAST_TRANSACTION_DATE TIMESTAMP(7),
    PENDING_DOCUMENTS NUMBER(5) DEFAULT 0,
    COMPLETED_DOCUMENTS NUMBER(5) DEFAULT 0,
    
    -- Status fields
    STATUS VARCHAR2(20) DEFAULT 'Active',
    LAST_ACTIVITY_AT TIMESTAMP(7) DEFAULT CURRENT_TIMESTAMP,
    LAST_ACTIVITY_TYPE VARCHAR2(50),
    
    -- Performance metrics
    AVERAGE_TRANSACTION_AMOUNT DECIMAL(18,2) DEFAULT 0,
    TRANSACTIONS_THIS_MONTH NUMBER(10) DEFAULT 0,
    MONTHLY_TRANSACTION_TOTAL DECIMAL(18,2) DEFAULT 0,
    
    -- Search optimization
    SEARCH_VECTOR CLOB,
    CREATED_AT TIMESTAMP(7) NOT NULL,
    UPDATED_AT TIMESTAMP(7) NOT NULL,
    
    CONSTRAINT PK_CUSTOMER_SUMMARY PRIMARY KEY (ID)
)
PARTITION BY RANGE (CREATED_AT) (
    PARTITION P_2024_Q1 VALUES LESS THAN (TO_DATE('2024-04-01', 'YYYY-MM-DD')),
    PARTITION P_2024_Q2 VALUES LESS THAN (TO_DATE('2024-07-01', 'YYYY-MM-DD')),
    PARTITION P_2024_Q3 VALUES LESS THAN (TO_DATE('2024-10-01', 'YYYY-MM-DD')),
    PARTITION P_2024_Q4 VALUES LESS THAN (TO_DATE('2025-01-01', 'YYYY-MM-DD')),
    PARTITION P_FUTURE VALUES LESS THAN (MAXVALUE)
);

-- Optimized indexes for common queries
CREATE INDEX IX_CUSTOMER_SUMMARY_EMAIL ON CUSTOMER_SUMMARY (EMAIL) LOCAL;
CREATE INDEX IX_CUSTOMER_SUMMARY_STATUS ON CUSTOMER_SUMMARY (STATUS) LOCAL;
CREATE INDEX IX_CUSTOMER_SUMMARY_LAST_ACTIVITY ON CUSTOMER_SUMMARY (LAST_ACTIVITY_AT) LOCAL;
CREATE INDEX IX_CUSTOMER_SUMMARY_TOTAL_TXN ON CUSTOMER_SUMMARY (TOTAL_TRANSACTIONS) LOCAL;
CREATE INDEX IX_CUSTOMER_SUMMARY_MONTHLY_TXN ON CUSTOMER_SUMMARY (TRANSACTIONS_THIS_MONTH) LOCAL;

-- Composite indexes for complex queries
CREATE INDEX IX_CUSTOMER_SUMMARY_STATUS_ACTIVITY ON CUSTOMER_SUMMARY (STATUS, LAST_ACTIVITY_AT) LOCAL;
CREATE INDEX IX_CUSTOMER_SUMMARY_EMAIL_STATUS ON CUSTOMER_SUMMARY (EMAIL, STATUS) LOCAL;
```

### 2.2 Transaction Summary Table (Time-Series Optimized)
```sql
CREATE TABLE TRANSACTION_SUMMARY (
    ID RAW(16) NOT NULL,
    CUSTOMER_ID RAW(16) NOT NULL,
    TYPE VARCHAR2(50) NOT NULL,
    AMOUNT DECIMAL(18,2) NOT NULL,
    CREATED_AT TIMESTAMP(7) NOT NULL,
    STATUS VARCHAR2(20) DEFAULT 'PENDING',
    REFERENCE_ID VARCHAR2(100),
    
    -- Denormalized customer data
    CUSTOMER_NAME VARCHAR2(200),
    CUSTOMER_EMAIL VARCHAR2(255),
    
    -- Time-series fields
    YEAR NUMBER(4) NOT NULL,
    MONTH NUMBER(2) NOT NULL,
    DAY NUMBER(2) NOT NULL,
    HOUR NUMBER(2) NOT NULL,
    
    -- Aggregated fields
    RUNNING_BALANCE DECIMAL(18,2) DEFAULT 0,
    TRANSACTION_SEQUENCE NUMBER(10) DEFAULT 0,
    
    -- Search optimization
    AMOUNT_RANGE VARCHAR2(20),
    TIME_OF_DAY VARCHAR2(20),
    DAY_OF_WEEK VARCHAR2(20),
    
    -- Performance fields
    CREATED_AT_TICKS NUMBER(19) NOT NULL,
    PARTITION_KEY VARCHAR2(20) NOT NULL,
    
    CONSTRAINT PK_TRANSACTION_SUMMARY PRIMARY KEY (ID)
)
PARTITION BY RANGE (CREATED_AT) (
    PARTITION P_TXN_2024_Q1 VALUES LESS THAN (TO_DATE('2024-04-01', 'YYYY-MM-DD')),
    PARTITION P_TXN_2024_Q2 VALUES LESS THAN (TO_DATE('2024-07-01', 'YYYY-MM-DD')),
    PARTITION P_TXN_2024_Q3 VALUES LESS THAN (TO_DATE('2024-10-01', 'YYYY-MM-DD')),
    PARTITION P_TXN_2024_Q4 VALUES LESS THAN (TO_DATE('2025-01-01', 'YYYY-MM-DD')),
    PARTITION P_TXN_FUTURE VALUES LESS THAN (MAXVALUE)
);

-- Time-series optimized indexes
CREATE INDEX IX_TXN_SUMMARY_CUSTOMER_TIME ON TRANSACTION_SUMMARY (CUSTOMER_ID, CREATED_AT_TICKS DESC) LOCAL;
CREATE INDEX IX_TXN_SUMMARY_TYPE_TIME ON TRANSACTION_SUMMARY (TYPE, CREATED_AT_TICKS DESC) LOCAL;
CREATE INDEX IX_TXN_SUMMARY_AMOUNT_RANGE ON TRANSACTION_SUMMARY (AMOUNT_RANGE) LOCAL;
CREATE INDEX IX_TXN_SUMMARY_TIME_OF_DAY ON TRANSACTION_SUMMARY (TIME_OF_DAY) LOCAL;
CREATE INDEX IX_TXN_SUMMARY_YEAR_MONTH ON TRANSACTION_SUMMARY (YEAR, MONTH) LOCAL;

-- Composite indexes for mobile app queries
CREATE INDEX IX_TXN_SUMMARY_CUSTOMER_RECENT ON TRANSACTION_SUMMARY (CUSTOMER_ID, CREATED_AT_TICKS DESC, TYPE) LOCAL;
CREATE INDEX IX_TXN_SUMMARY_STATUS_TIME ON TRANSACTION_SUMMARY (STATUS, CREATED_AT_TICKS DESC) LOCAL;
```

### 2.3 Document Summary Table
```sql
CREATE TABLE DOCUMENT_SUMMARY (
    ID RAW(16) NOT NULL,
    CUSTOMER_ID RAW(16) NOT NULL,
    FILE_NAME VARCHAR2(255) NOT NULL,
    TYPE VARCHAR2(50) NOT NULL,
    FILE_SIZE NUMBER(19) NOT NULL,
    FILE_PATH VARCHAR2(500) NOT NULL,
    UPLOADED_AT TIMESTAMP(7) NOT NULL,
    STATUS VARCHAR2(20) DEFAULT 'ACTIVE',
    
    -- Denormalized customer data
    CUSTOMER_NAME VARCHAR2(200),
    CUSTOMER_EMAIL VARCHAR2(255),
    
    -- Processing status
    PROCESSING_STATUS VARCHAR2(20) DEFAULT 'Pending',
    PROCESSED_AT TIMESTAMP(7),
    PROCESSING_ERROR CLOB,
    
    -- OCR and validation
    HAS_OCR_DATA CHAR(1) DEFAULT 'N',
    EXTRACTED_TEXT CLOB,
    IS_VALIDATED CHAR(1) DEFAULT 'N',
    VALIDATION_RESULT CLOB,
    
    -- Time-based fields
    YEAR NUMBER(4) NOT NULL,
    MONTH NUMBER(2) NOT NULL,
    DAY NUMBER(2) NOT NULL,
    
    -- Search optimization
    SEARCH_VECTOR CLOB,
    FILE_TYPE_CATEGORY VARCHAR2(20),
    SIZE_CATEGORY VARCHAR2(20),
    
    CONSTRAINT PK_DOCUMENT_SUMMARY PRIMARY KEY (ID)
)
PARTITION BY LIST (TYPE) (
    PARTITION P_DOC_IDENTITY VALUES ('IdentityProof'),
    PARTITION P_DOC_INCOME VALUES ('IncomeStatement'),
    PARTITION P_DOC_PROPERTY VALUES ('PropertyDeed'),
    PARTITION P_DOC_OTHER VALUES ('Other')
);

-- Optimized indexes for document queries
CREATE INDEX IX_DOC_SUMMARY_CUSTOMER ON DOCUMENT_SUMMARY (CUSTOMER_ID) LOCAL;
CREATE INDEX IX_DOC_SUMMARY_STATUS ON DOCUMENT_SUMMARY (STATUS) LOCAL;
CREATE INDEX IX_DOC_SUMMARY_PROCESSING_STATUS ON DOCUMENT_SUMMARY (PROCESSING_STATUS) LOCAL;
CREATE INDEX IX_DOC_SUMMARY_UPLOADED_AT ON DOCUMENT_SUMMARY (UPLOADED_AT) LOCAL;
CREATE INDEX IX_DOC_SUMMARY_TYPE_CATEGORY ON DOCUMENT_SUMMARY (TYPE, FILE_TYPE_CATEGORY) LOCAL;
```

## 3. Materialized Views for Real-Time Analytics

### 3.1 Customer Dashboard View
```sql
CREATE MATERIALIZED VIEW MV_CUSTOMER_DASHBOARD
REFRESH FAST ON COMMIT
AS
SELECT 
    cs.ID,
    cs.FIRST_NAME,
    cs.LAST_NAME,
    cs.EMAIL,
    cs.STATUS,
    cs.TOTAL_TRANSACTIONS,
    cs.TOTAL_TRANSACTION_AMOUNT,
    cs.LAST_TRANSACTION_DATE,
    cs.PENDING_DOCUMENTS,
    cs.COMPLETED_DOCUMENTS,
    cs.TRANSACTIONS_THIS_MONTH,
    cs.MONTHLY_TRANSACTION_TOTAL,
    cs.AVERAGE_TRANSACTION_AMOUNT,
    cs.LAST_ACTIVITY_AT,
    cs.LAST_ACTIVITY_TYPE,
    
    -- Additional calculated fields
    CASE 
        WHEN cs.TOTAL_TRANSACTIONS = 0 THEN 'New Customer'
        WHEN cs.TOTAL_TRANSACTIONS < 10 THEN 'Low Activity'
        WHEN cs.TOTAL_TRANSACTIONS < 50 THEN 'Medium Activity'
        ELSE 'High Activity'
    END as ACTIVITY_LEVEL,
    
    CASE 
        WHEN cs.MONTHLY_TRANSACTION_TOTAL = 0 THEN 'No Activity'
        WHEN cs.MONTHLY_TRANSACTION_TOTAL < 1000 THEN 'Low Value'
        WHEN cs.MONTHLY_TRANSACTION_TOTAL < 10000 THEN 'Medium Value'
        ELSE 'High Value'
    END as VALUE_TIER,
    
    -- Risk assessment
    CASE 
        WHEN cs.PENDING_DOCUMENTS > 3 THEN 'High Risk'
        WHEN cs.PENDING_DOCUMENTS > 1 THEN 'Medium Risk'
        ELSE 'Low Risk'
    END as RISK_LEVEL
    
FROM CUSTOMER_SUMMARY cs;

-- Index for dashboard queries
CREATE INDEX IX_MV_CUSTOMER_DASHBOARD_EMAIL ON MV_CUSTOMER_DASHBOARD (EMAIL);
CREATE INDEX IX_MV_CUSTOMER_DASHBOARD_STATUS ON MV_CUSTOMER_DASHBOARD (STATUS);
CREATE INDEX IX_MV_CUSTOMER_DASHBOARD_ACTIVITY ON MV_CUSTOMER_DASHBOARD (ACTIVITY_LEVEL);
CREATE INDEX IX_MV_CUSTOMER_DASHBOARD_VALUE ON MV_CUSTOMER_DASHBOARD (VALUE_TIER);
CREATE INDEX IX_MV_CUSTOMER_DASHBOARD_RISK ON MV_CUSTOMER_DASHBOARD (RISK_LEVEL);
```

### 3.2 Transaction Analytics View
```sql
CREATE MATERIALIZED VIEW MV_TRANSACTION_ANALYTICS
REFRESH FAST ON COMMIT
AS
SELECT 
    CUSTOMER_ID,
    TYPE,
    YEAR,
    MONTH,
    DAY,
    HOUR,
    COUNT(*) as TRANSACTION_COUNT,
    SUM(AMOUNT) as TOTAL_AMOUNT,
    AVG(AMOUNT) as AVERAGE_AMOUNT,
    MIN(AMOUNT) as MIN_AMOUNT,
    MAX(AMOUNT) as MAX_AMOUNT,
    COUNT(DISTINCT CUSTOMER_ID) as UNIQUE_CUSTOMERS,
    
    -- Time-based analysis
    CASE 
        WHEN HOUR BETWEEN 6 AND 11 THEN 'Morning'
        WHEN HOUR BETWEEN 12 AND 17 THEN 'Afternoon'
        WHEN HOUR BETWEEN 18 AND 21 THEN 'Evening'
        ELSE 'Night'
    END as TIME_PERIOD,
    
    -- Day analysis
    CASE 
        WHEN DAY_OF_WEEK IN ('Saturday', 'Sunday') THEN 'Weekend'
        ELSE 'Weekday'
    END as DAY_TYPE
    
FROM TRANSACTION_SUMMARY
GROUP BY CUSTOMER_ID, TYPE, YEAR, MONTH, DAY, HOUR, DAY_OF_WEEK;

-- Indexes for analytics queries
CREATE INDEX IX_MV_TXN_ANALYTICS_CUSTOMER ON MV_TRANSACTION_ANALYTICS (CUSTOMER_ID, YEAR, MONTH);
CREATE INDEX IX_MV_TXN_ANALYTICS_TYPE ON MV_TRANSACTION_ANALYTICS (TYPE, YEAR, MONTH);
CREATE INDEX IX_MV_TXN_ANALYTICS_TIME ON MV_TRANSACTION_ANALYTICS (TIME_PERIOD, DAY_TYPE);
```

## 4. Caching Strategy for Real-Time Queries

### 4.1 Multi-Level Cache Implementation
```csharp
public class RealTimeCacheService
{
    private readonly IMemoryCache _memoryCache;
    private readonly IDatabase _redis;
    private readonly ILogger<RealTimeCacheService> _logger;

    // Customer summary cache
    public async Task<CustomerSummary> GetCustomerSummaryAsync(Guid customerId)
    {
        var cacheKey = $"customer:summary:{customerId}";
        
        // Level 1: Memory cache (5 minutes)
        if (_memoryCache.TryGetValue(cacheKey, out CustomerSummary cachedCustomer))
        {
            return cachedCustomer;
        }

        // Level 2: Redis cache (1 hour)
        try
        {
            var redisValue = await _redis.StringGetAsync(cacheKey);
            if (redisValue.HasValue)
            {
                var customer = JsonSerializer.Deserialize<CustomerSummary>(redisValue);
                _memoryCache.Set(cacheKey, customer, TimeSpan.FromMinutes(5));
                return customer;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache miss for customer {CustomerId}", customerId);
        }

        // Level 3: Database
        var customerFromDb = await GetCustomerSummaryFromDatabaseAsync(customerId);
        
        // Cache in both levels
        _memoryCache.Set(cacheKey, customerFromDb, TimeSpan.FromMinutes(5));
        try
        {
            await _redis.StringSetAsync(cacheKey, JsonSerializer.Serialize(customerFromDb), TimeSpan.FromHours(1));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cache customer {CustomerId} in Redis", customerId);
        }

        return customerFromDb;
    }

    // Recent transactions cache
    public async Task<List<TransactionSummary>> GetRecentTransactionsAsync(Guid customerId, int limit = 10)
    {
        var cacheKey = $"transactions:recent:{customerId}:{limit}";
        
        // Check memory cache first
        if (_memoryCache.TryGetValue(cacheKey, out List<TransactionSummary> cachedTransactions))
        {
            return cachedTransactions;
        }

        // Check Redis cache
        try
        {
            var redisValue = await _redis.StringGetAsync(cacheKey);
            if (redisValue.HasValue)
            {
                var transactions = JsonSerializer.Deserialize<List<TransactionSummary>>(redisValue);
                _memoryCache.Set(cacheKey, transactions, TimeSpan.FromMinutes(2));
                return transactions;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache miss for recent transactions {CustomerId}", customerId);
        }

        // Get from database
        var transactionsFromDb = await GetRecentTransactionsFromDatabaseAsync(customerId, limit);
        
        // Cache results
        _memoryCache.Set(cacheKey, transactionsFromDb, TimeSpan.FromMinutes(2));
        try
        {
            await _redis.StringSetAsync(cacheKey, JsonSerializer.Serialize(transactionsFromDb), TimeSpan.FromMinutes(10));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cache recent transactions for {CustomerId}", customerId);
        }

        return transactionsFromDb;
    }
}
```

### 4.2 Cache Invalidation Strategy
```csharp
public class CacheInvalidationService
{
    private readonly IMemoryCache _memoryCache;
    private readonly IDatabase _redis;
    private readonly ILogger<CacheInvalidationService> _logger;

    public async Task InvalidateCustomerCacheAsync(Guid customerId)
    {
        var patterns = new[]
        {
            $"customer:summary:{customerId}",
            $"customer:dashboard:{customerId}",
            $"transactions:recent:{customerId}:*",
            $"documents:customer:{customerId}:*"
        };

        foreach (var pattern in patterns)
        {
            // Clear memory cache
            if (pattern.EndsWith("*"))
            {
                // For wildcard patterns, we need to track keys
                await InvalidateMemoryCacheByPatternAsync(pattern);
            }
            else
            {
                _memoryCache.Remove(pattern);
            }

            // Clear Redis cache
            try
            {
                if (pattern.EndsWith("*"))
                {
                    var keys = await _redis.ScriptEvaluateAsync(
                        "return redis.call('keys', ARGV[1])",
                        values: new RedisValue[] { pattern });
                    
                    if (keys.IsNull == false && keys.Type == ResultType.MultiBulk)
                    {
                        var keyArray = (RedisValue[])keys;
                        if (keyArray.Length > 0)
                        {
                            await _redis.KeyDeleteAsync(keyArray);
                        }
                    }
                }
                else
                {
                    await _redis.KeyDeleteAsync(pattern);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to invalidate Redis cache for pattern {Pattern}", pattern);
            }
        }
    }

    private async Task InvalidateMemoryCacheByPatternAsync(string pattern)
    {
        // This is a simplified approach - in production, you'd want to track cache keys
        // or use a more sophisticated cache invalidation mechanism
        _logger.LogInformation("Invalidating memory cache for pattern {Pattern}", pattern);
    }
}
```

## 5. Query Optimization for Mobile Apps

### 5.1 Optimized Repository Methods
```csharp
public class OptimizedCustomerRepository
{
    private readonly IDbConnection _connection;
    private readonly RealTimeCacheService _cacheService;

    public async Task<CustomerSummary> GetCustomerSummaryAsync(Guid customerId)
    {
        // Try cache first
        var cached = await _cacheService.GetCustomerSummaryAsync(customerId);
        if (cached != null)
        {
            return cached;
        }

        // Optimized query with minimal data transfer
        var sql = @"
            SELECT 
                ID, FIRST_NAME, LAST_NAME, EMAIL, PHONE, IMAGE_URL,
                TOTAL_TRANSACTIONS, TOTAL_TRANSACTION_AMOUNT, LAST_TRANSACTION_DATE,
                PENDING_DOCUMENTS, COMPLETED_DOCUMENTS, STATUS,
                TRANSACTIONS_THIS_MONTH, MONTHLY_TRANSACTION_TOTAL,
                AVERAGE_TRANSACTION_AMOUNT, LAST_ACTIVITY_AT, LAST_ACTIVITY_TYPE
            FROM CUSTOMER_SUMMARY 
            WHERE ID = :customerId";

        var customer = await _connection.QueryFirstOrDefaultAsync<CustomerSummary>(sql, new { customerId });
        
        if (customer != null)
        {
            await _cacheService.CacheCustomerSummaryAsync(customer);
        }

        return customer;
    }

    public async Task<List<TransactionSummary>> GetRecentTransactionsAsync(Guid customerId, int limit = 10)
    {
        // Try cache first
        var cached = await _cacheService.GetRecentTransactionsAsync(customerId, limit);
        if (cached != null && cached.Count > 0)
        {
            return cached;
        }

        // Optimized query with time-series index
        var sql = @"
            SELECT * FROM (
                SELECT 
                    ID, CUSTOMER_ID, TYPE, AMOUNT, CREATED_AT, STATUS, REFERENCE_ID,
                    CUSTOMER_NAME, CUSTOMER_EMAIL, AMOUNT_RANGE, TIME_OF_DAY, DAY_OF_WEEK
                FROM TRANSACTION_SUMMARY 
                WHERE CUSTOMER_ID = :customerId
                ORDER BY CREATED_AT_TICKS DESC
            ) WHERE ROWNUM <= :limit";

        var transactions = await _connection.QueryAsync<TransactionSummary>(sql, new { customerId, limit });
        var transactionList = transactions.ToList();

        if (transactionList.Count > 0)
        {
            await _cacheService.CacheRecentTransactionsAsync(customerId, transactionList);
        }

        return transactionList;
    }

    public async Task<List<DocumentSummary>> GetCustomerDocumentsAsync(Guid customerId, DocumentType? type = null)
    {
        var sql = @"
            SELECT 
                ID, CUSTOMER_ID, FILE_NAME, TYPE, FILE_SIZE, FILE_PATH,
                UPLOADED_AT, STATUS, PROCESSING_STATUS, HAS_OCR_DATA,
                IS_VALIDATED, FILE_TYPE_CATEGORY, SIZE_CATEGORY
            FROM DOCUMENT_SUMMARY 
            WHERE CUSTOMER_ID = :customerId";

        var parameters = new { customerId };
        
        if (type.HasValue)
        {
            sql += " AND TYPE = :type";
            parameters = new { customerId, type = type.Value.ToString() };
        }

        sql += " ORDER BY UPLOADED_AT DESC";

        return (await _connection.QueryAsync<DocumentSummary>(sql, parameters)).ToList();
    }
}
```

## 6. Performance Monitoring and Optimization

### 6.1 Query Performance Monitoring
```csharp
public class QueryPerformanceMonitor
{
    private readonly ILogger<QueryPerformanceMonitor> _logger;
    private readonly IMetrics _metrics;

    public async Task<T> MonitorQueryAsync<T>(string queryName, Func<Task<T>> query)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var result = await query();
            stopwatch.Stop();
            
            _metrics.RecordQueryDuration(queryName, stopwatch.ElapsedMilliseconds);
            _logger.LogInformation("Query {QueryName} completed in {Duration}ms", 
                queryName, stopwatch.ElapsedMilliseconds);
            
            return result;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _metrics.RecordQueryError(queryName);
            _logger.LogError(ex, "Query {QueryName} failed after {Duration}ms", 
                queryName, stopwatch.ElapsedMilliseconds);
            throw;
        }
    }
}
```

This read-optimized entity model provides efficient real-time queries for mobile applications, with denormalized data structures, optimized indexes, materialized views, and multi-level caching strategies to ensure fast response times and excellent user experience.
