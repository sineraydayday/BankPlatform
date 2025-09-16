# Data Storage Model Design for Bank Platform

## Overview
This document outlines the data storage architecture designed to handle millions of rows across customer profiles, transaction events, and loan documents while maintaining microservice boundaries and ensuring optimal performance.

## Current Schema Analysis

### Existing Schemas
1. **CUSTOMER Schema**: Customer profile data
2. **DOC_USER Schema**: Document management
3. **TXN_USER Schema**: Transaction processing

## Optimized Data Storage Design

### 1. Write-Optimized Storage Model

#### Customer Service Schema (CUSTOMER)
```sql
-- Main customer table with partitioning
CREATE TABLE CUSTOMERS (
    ID RAW(16) NOT NULL,
    FIRST_NAME VARCHAR2(100) NOT NULL,
    LAST_NAME VARCHAR2(100) NOT NULL,
    EMAIL VARCHAR2(255) NOT NULL,
    PHONE VARCHAR2(32),
    IMAGE_URL VARCHAR2(500),
    IMAGE_FORMAT VARCHAR2(20),
    IMAGE_SIZE NUMBER(19),
    CREATED_AT TIMESTAMP(7) NOT NULL,
    UPDATED_AT TIMESTAMP(7) NOT NULL,
    VERSION NUMBER(10) DEFAULT 1,
    CONSTRAINT PK_CUSTOMERS PRIMARY KEY (ID)
)
PARTITION BY RANGE (CREATED_AT) (
    PARTITION P_2024_Q1 VALUES LESS THAN (TO_DATE('2024-04-01', 'YYYY-MM-DD')),
    PARTITION P_2024_Q2 VALUES LESS THAN (TO_DATE('2024-07-01', 'YYYY-MM-DD')),
    PARTITION P_2024_Q3 VALUES LESS THAN (TO_DATE('2024-10-01', 'YYYY-MM-DD')),
    PARTITION P_2024_Q4 VALUES LESS THAN (TO_DATE('2025-01-01', 'YYYY-MM-DD')),
    PARTITION P_FUTURE VALUES LESS THAN (MAXVALUE)
);

-- Indexes for write optimization
CREATE INDEX IX_CUSTOMERS_EMAIL ON CUSTOMERS (EMAIL) LOCAL;
CREATE INDEX IX_CUSTOMERS_CREATED_AT ON CUSTOMERS (CREATED_AT) LOCAL;
CREATE INDEX IX_CUSTOMERS_PHONE ON CUSTOMERS (PHONE) LOCAL;

-- Customer audit trail for compliance
CREATE TABLE CUSTOMER_AUDIT (
    AUDIT_ID RAW(16) NOT NULL,
    CUSTOMER_ID RAW(16) NOT NULL,
    ACTION_TYPE VARCHAR2(20) NOT NULL, -- INSERT, UPDATE, DELETE
    OLD_VALUES CLOB,
    NEW_VALUES CLOB,
    CHANGED_BY VARCHAR2(100),
    CHANGED_AT TIMESTAMP(7) NOT NULL,
    CONSTRAINT PK_CUSTOMER_AUDIT PRIMARY KEY (AUDIT_ID)
)
PARTITION BY RANGE (CHANGED_AT) (
    PARTITION P_AUDIT_2024_Q1 VALUES LESS THAN (TO_DATE('2024-04-01', 'YYYY-MM-DD')),
    PARTITION P_AUDIT_2024_Q2 VALUES LESS THAN (TO_DATE('2024-07-01', 'YYYY-MM-DD')),
    PARTITION P_AUDIT_2024_Q3 VALUES LESS THAN (TO_DATE('2024-10-01', 'YYYY-MM-DD')),
    PARTITION P_AUDIT_2024_Q4 VALUES LESS THAN (TO_DATE('2025-01-01', 'YYYY-MM-DD')),
    PARTITION P_AUDIT_FUTURE VALUES LESS THAN (MAXVALUE)
);
```

#### Transaction Service Schema (TXN_USER)
```sql
-- Main transaction table with hash partitioning
CREATE TABLE TRANSACTIONS (
    ID RAW(16) NOT NULL,
    CUSTOMER_ID RAW(16) NOT NULL,
    TYPE VARCHAR2(50) NOT NULL,
    AMOUNT DECIMAL(18,2) NOT NULL,
    CREATED_AT TIMESTAMP(7) NOT NULL,
    STATUS VARCHAR2(20) DEFAULT 'PENDING',
    REFERENCE_ID VARCHAR2(100),
    METADATA CLOB,
    CONSTRAINT PK_TRANSACTIONS PRIMARY KEY (ID)
)
PARTITION BY HASH (CUSTOMER_ID) PARTITIONS 16;

-- Indexes for transaction queries
CREATE INDEX IX_TRANSACTIONS_CUSTOMER_ID ON TRANSACTIONS (CUSTOMER_ID) LOCAL;
CREATE INDEX IX_TRANSACTIONS_CREATED_AT ON TRANSACTIONS (CREATED_AT) LOCAL;
CREATE INDEX IX_TRANSACTIONS_TYPE ON TRANSACTIONS (TYPE) LOCAL;
CREATE INDEX IX_TRANSACTIONS_STATUS ON TRANSACTIONS (STATUS) LOCAL;

-- Transaction events for audit and processing
CREATE TABLE TRANSACTION_EVENTS (
    EVENT_ID RAW(16) NOT NULL,
    TRANSACTION_ID RAW(16) NOT NULL,
    EVENT_TYPE VARCHAR2(50) NOT NULL,
    EVENT_DATA CLOB NOT NULL,
    PROCESSED_AT TIMESTAMP(7) NOT NULL,
    STATUS VARCHAR2(20) DEFAULT 'PENDING',
    RETRY_COUNT NUMBER(3) DEFAULT 0,
    CONSTRAINT PK_TRANSACTION_EVENTS PRIMARY KEY (EVENT_ID)
)
PARTITION BY RANGE (PROCESSED_AT) (
    PARTITION P_EVENTS_2024_Q1 VALUES LESS THAN (TO_DATE('2024-04-01', 'YYYY-MM-DD')),
    PARTITION P_EVENTS_2024_Q2 VALUES LESS THAN (TO_DATE('2024-07-01', 'YYYY-MM-DD')),
    PARTITION P_EVENTS_2024_Q3 VALUES LESS THAN (TO_DATE('2024-10-01', 'YYYY-MM-DD')),
    PARTITION P_EVENTS_2024_Q4 VALUES LESS THAN (TO_DATE('2025-01-01', 'YYYY-MM-DD')),
    PARTITION P_EVENTS_FUTURE VALUES LESS THAN (MAXVALUE)
);
```

#### Document Service Schema (DOC_USER)
```sql
-- Main document table with list partitioning
CREATE TABLE DOCUMENTS (
    ID RAW(16) NOT NULL,
    CUSTOMER_ID RAW(16) NOT NULL,
    FILE_NAME VARCHAR2(255) NOT NULL,
    FILE_TYPE VARCHAR2(50) NOT NULL,
    FILE_SIZE NUMBER(19) NOT NULL,
    FILE_PATH VARCHAR2(500) NOT NULL,
    TYPE VARCHAR2(50) NOT NULL,
    UPLOADED_BY VARCHAR2(100),
    UPLOADED_AT TIMESTAMP(7) NOT NULL,
    STATUS VARCHAR2(20) DEFAULT 'ACTIVE',
    METADATA CLOB,
    CONSTRAINT PK_DOCUMENTS PRIMARY KEY (ID)
)
PARTITION BY LIST (TYPE) (
    PARTITION P_IDENTITY_PROOF VALUES ('IdentityProof'),
    PARTITION P_INCOME_STATEMENT VALUES ('IncomeStatement'),
    PARTITION P_PROPERTY_DEED VALUES ('PropertyDeed'),
    PARTITION P_OTHER VALUES ('Other')
);

-- Indexes for document queries
CREATE INDEX IX_DOCUMENTS_CUSTOMER_ID ON DOCUMENTS (CUSTOMER_ID) LOCAL;
CREATE INDEX IX_DOCUMENTS_UPLOADED_AT ON DOCUMENTS (UPLOADED_AT) LOCAL;
CREATE INDEX IX_DOCUMENTS_TYPE ON DOCUMENTS (TYPE) LOCAL;
CREATE INDEX IX_DOCUMENTS_STATUS ON DOCUMENTS (STATUS) LOCAL;

-- Document processing queue
CREATE TABLE DOCUMENT_PROCESSING_QUEUE (
    QUEUE_ID RAW(16) NOT NULL,
    DOCUMENT_ID RAW(16) NOT NULL,
    PROCESSING_TYPE VARCHAR2(50) NOT NULL, -- OCR, VALIDATION, EXTRACTION
    STATUS VARCHAR2(20) DEFAULT 'PENDING',
    PRIORITY NUMBER(3) DEFAULT 5,
    CREATED_AT TIMESTAMP(7) NOT NULL,
    PROCESSED_AT TIMESTAMP(7),
    ERROR_MESSAGE CLOB,
    RETRY_COUNT NUMBER(3) DEFAULT 0,
    CONSTRAINT PK_DOC_PROCESSING_QUEUE PRIMARY KEY (QUEUE_ID)
);
```

### 2. Read-Optimized Storage Model

#### Customer Analytics View
```sql
-- Materialized view for customer analytics
CREATE MATERIALIZED VIEW MV_CUSTOMER_ANALYTICS
REFRESH FAST ON COMMIT
AS
SELECT 
    c.ID,
    c.FIRST_NAME,
    c.LAST_NAME,
    c.EMAIL,
    c.CREATED_AT,
    COUNT(t.ID) as TRANSACTION_COUNT,
    SUM(t.AMOUNT) as TOTAL_TRANSACTION_AMOUNT,
    COUNT(d.ID) as DOCUMENT_COUNT,
    MAX(t.CREATED_AT) as LAST_TRANSACTION_DATE
FROM CUSTOMERS c
LEFT JOIN TRANSACTIONS t ON c.ID = t.CUSTOMER_ID
LEFT JOIN DOCUMENTS d ON c.ID = d.CUSTOMER_ID
GROUP BY c.ID, c.FIRST_NAME, c.LAST_NAME, c.EMAIL, c.CREATED_AT;

-- Index for materialized view
CREATE INDEX IX_MV_CUSTOMER_ANALYTICS_EMAIL ON MV_CUSTOMER_ANALYTICS (EMAIL);
CREATE INDEX IX_MV_CUSTOMER_ANALYTICS_CREATED_AT ON MV_CUSTOMER_ANALYTICS (CREATED_AT);
```

#### Transaction Summary View
```sql
-- Materialized view for transaction summaries
CREATE MATERIALIZED VIEW MV_TRANSACTION_SUMMARY
REFRESH FAST ON COMMIT
AS
SELECT 
    CUSTOMER_ID,
    TYPE,
    DATE_TRUNC('DAY', CREATED_AT) as TRANSACTION_DATE,
    COUNT(*) as TRANSACTION_COUNT,
    SUM(AMOUNT) as TOTAL_AMOUNT,
    AVG(AMOUNT) as AVG_AMOUNT,
    MIN(AMOUNT) as MIN_AMOUNT,
    MAX(AMOUNT) as MAX_AMOUNT
FROM TRANSACTIONS
GROUP BY CUSTOMER_ID, TYPE, DATE_TRUNC('DAY', CREATED_AT);

-- Index for transaction summary
CREATE INDEX IX_MV_TXN_SUMMARY_CUSTOMER_DATE ON MV_TRANSACTION_SUMMARY (CUSTOMER_ID, TRANSACTION_DATE);
CREATE INDEX IX_MV_TXN_SUMMARY_TYPE ON MV_TRANSACTION_SUMMARY (TYPE);
```

### 3. Data Lifecycle Management

#### Archiving Strategy
```sql
-- Archive old transactions (older than 7 years)
CREATE TABLE TRANSACTIONS_ARCHIVE (
    ID RAW(16) NOT NULL,
    CUSTOMER_ID RAW(16) NOT NULL,
    TYPE VARCHAR2(50) NOT NULL,
    AMOUNT DECIMAL(18,2) NOT NULL,
    CREATED_AT TIMESTAMP(7) NOT NULL,
    STATUS VARCHAR2(20),
    REFERENCE_ID VARCHAR2(100),
    METADATA CLOB,
    ARCHIVED_AT TIMESTAMP(7) DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT PK_TRANSACTIONS_ARCHIVE PRIMARY KEY (ID)
)
PARTITION BY RANGE (ARCHIVED_AT) (
    PARTITION P_ARCHIVE_2024 VALUES LESS THAN (TO_DATE('2025-01-01', 'YYYY-MM-DD')),
    PARTITION P_ARCHIVE_2025 VALUES LESS THAN (TO_DATE('2026-01-01', 'YYYY-MM-DD')),
    PARTITION P_ARCHIVE_FUTURE VALUES LESS THAN (MAXVALUE)
);

-- Archive procedure
CREATE OR REPLACE PROCEDURE ARCHIVE_OLD_TRANSACTIONS
AS
BEGIN
    INSERT INTO TRANSACTIONS_ARCHIVE
    SELECT *, CURRENT_TIMESTAMP
    FROM TRANSACTIONS
    WHERE CREATED_AT < ADD_MONTHS(CURRENT_TIMESTAMP, -84); -- 7 years
    
    DELETE FROM TRANSACTIONS
    WHERE CREATED_AT < ADD_MONTHS(CURRENT_TIMESTAMP, -84);
    
    COMMIT;
END;
```

### 4. Performance Optimization

#### Connection Pooling Configuration
```csharp
// In appsettings.json
{
  "ConnectionStrings": {
    "Oracle": "Data Source=localhost:1521/XE;User Id=bank_user;Password=bank_password;Pooling=true;Min Pool Size=5;Max Pool Size=100;Connection Timeout=30;"
  }
}
```

#### Caching Strategy
```csharp
// Redis caching configuration
{
  "Redis": {
    "ConnectionString": "localhost:6379",
    "Database": 0,
    "KeyPrefix": "bank:",
    "DefaultExpiration": "01:00:00"
  }
}
```

### 5. Data Security

#### Encryption at Rest
```sql
-- Enable Transparent Data Encryption
ALTER SYSTEM SET ENCRYPTION_WALLET_LOCATION = 'file:/opt/oracle/wallet' SCOPE=SPFILE;

-- Encrypt sensitive columns
ALTER TABLE CUSTOMERS MODIFY (EMAIL ENCRYPT USING 'AES256');
ALTER TABLE CUSTOMERS MODIFY (PHONE ENCRYPT USING 'AES256');
```

#### Row-Level Security
```sql
-- Create security policies
CREATE OR REPLACE FUNCTION CUSTOMER_ACCESS_POLICY(
    schema_name VARCHAR2,
    table_name VARCHAR2
) RETURN VARCHAR2
AS
BEGIN
    RETURN 'CUSTOMER_ID = SYS_CONTEXT(''USERENV'', ''CLIENT_IDENTIFIER'')';
END;

-- Apply security policy
BEGIN
    DBMS_RLS.ADD_POLICY(
        object_schema => 'CUSTOMER',
        object_name => 'CUSTOMERS',
        policy_name => 'CUSTOMER_ACCESS_POLICY',
        function_schema => 'CUSTOMER',
        policy_function => 'CUSTOMER_ACCESS_POLICY',
        statement_types => 'SELECT,UPDATE,DELETE'
    );
END;
```

## Scalability Considerations

### 1. Horizontal Scaling
- **Database Sharding**: Partition by customer_id hash
- **Read Replicas**: Multiple read-only instances
- **Connection Pooling**: Optimize connection management

### 2. Vertical Scaling
- **Memory Optimization**: Increase SGA/PGA sizes
- **CPU Optimization**: Parallel processing for large queries
- **Storage Optimization**: SSD storage for better I/O

### 3. Monitoring and Maintenance
- **Performance Monitoring**: AWR reports and real-time monitoring
- **Index Maintenance**: Regular index rebuilds and statistics updates
- **Partition Maintenance**: Automated partition management

## Implementation Timeline

1. Implement partitioning strategy
2. Create materialized views
3. Set up connection pooling

1. Implement caching layer
2. Add performance monitoring
3. Create archiving procedures

### Phase 3: Security (Week 5-6)
1. Implement encryption
2. Add row-level security
3. Set up audit trails

### Phase 4: Scaling (Week 7-8)
1. Implement read replicas
2. Add horizontal scaling
3. Performance tuning

This design ensures the system can handle millions of rows while maintaining microservice boundaries and providing optimal performance for both read and write operations.
