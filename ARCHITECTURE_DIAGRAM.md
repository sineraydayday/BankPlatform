# Bank Platform - Architecture Diagrams

## 1. High-Level System Architecture

```mermaid
graph TB
    subgraph "Client Layer"
        Angular[Angular Frontend]
        Mobile[Mobile App]
        ATM[ATM Terminal]
    end
    
    subgraph "API Gateway Layer"
        Ocelot[Ocelot API Gateway]
        LB[Load Balancer]
    end
    
    subgraph "Microservices Layer"
        CustomerAPI[Customer Service API]
        TransactionAPI[Transaction Service API]
        DocumentAPI[Document Service API]
    end
    
    subgraph "Application Layer"
        CustomerApp[Customer Application]
        TransactionApp[Transaction Application]
        DocumentApp[Document Application]
    end
    
    subgraph "Infrastructure Layer"
        Oracle[(Oracle Database)]
        Redis[(Redis Cluster)]
        RabbitMQ[RabbitMQ Cluster]
        FileStorage[File Storage]
    end
    
    subgraph "Monitoring Layer"
        Prometheus[Prometheus]
        Grafana[Grafana]
        AppInsights[Application Insights]
    end
    
    Angular --> Ocelot
    Mobile --> Ocelot
    ATM --> Ocelot
    
    Ocelot --> LB
    LB --> CustomerAPI
    LB --> TransactionAPI
    LB --> DocumentAPI
    
    CustomerAPI --> CustomerApp
    TransactionAPI --> TransactionApp
    DocumentAPI --> DocumentApp
    
    CustomerApp --> Oracle
    CustomerApp --> Redis
    CustomerApp --> FileStorage
    
    TransactionApp --> Oracle
    TransactionApp --> Redis
    TransactionApp --> RabbitMQ
    
    DocumentApp --> Oracle
    DocumentApp --> FileStorage
    
    CustomerAPI --> Prometheus
    TransactionAPI --> Prometheus
    DocumentAPI --> Prometheus
    
    Prometheus --> Grafana
    CustomerAPI --> AppInsights
    TransactionAPI --> AppInsights
    DocumentAPI --> AppInsights
```

## 2. Microservices Communication Flow

```mermaid
sequenceDiagram
    participant Client
    participant Gateway
    participant CustomerService
    participant TransactionService
    participant DocumentService
    participant Database
    participant Cache
    participant MessageQueue
    
    Client->>Gateway: API Request
    Gateway->>CustomerService: Route Request
    
    CustomerService->>Cache: Check Cache
    alt Cache Hit
        Cache-->>CustomerService: Return Cached Data
    else Cache Miss
        CustomerService->>Database: Query Database
        Database-->>CustomerService: Return Data
        CustomerService->>Cache: Update Cache
    end
    
    CustomerService->>MessageQueue: Publish Event
    MessageQueue->>TransactionService: Consume Event
    MessageQueue->>DocumentService: Consume Event
    
    CustomerService-->>Gateway: Return Response
    Gateway-->>Client: Return Response
```

## 3. Data Flow Architecture

```mermaid
graph LR
    subgraph "Data Sources"
        UserInput[User Input]
        ExternalAPI[External APIs]
        Events[System Events]
    end
    
    subgraph "Processing Layer"
        Validation[Data Validation]
        Transformation[Data Transformation]
        Enrichment[Data Enrichment]
    end
    
    subgraph "Storage Layer"
        WriteDB[(Write Database)]
        ReadDB[(Read Database)]
        Cache[(Redis Cache)]
        FileStore[File Storage]
    end
    
    subgraph "Analytics Layer"
        MaterializedViews[Materialized Views]
        DataWarehouse[Data Warehouse]
        Reports[Reporting]
    end
    
    UserInput --> Validation
    ExternalAPI --> Validation
    Events --> Validation
    
    Validation --> Transformation
    Transformation --> Enrichment
    
    Enrichment --> WriteDB
    Enrichment --> Cache
    Enrichment --> FileStore
    
    WriteDB --> ReadDB
    WriteDB --> MaterializedViews
    
    MaterializedViews --> DataWarehouse
    DataWarehouse --> Reports
```

## 4. Fault Tolerance Architecture

```mermaid
graph TB
    subgraph "Service Layer"
        Service1[Service Instance 1]
        Service2[Service Instance 2]
        Service3[Service Instance 3]
    end
    
    subgraph "Resilience Patterns"
        Retry[Retry Policy]
        CircuitBreaker[Circuit Breaker]
        Timeout[Timeout Policy]
        Fallback[Fallback Service]
    end
    
    subgraph "Infrastructure"
        DB[(Database)]
        Cache[(Cache)]
        Queue[Message Queue]
    end
    
    Service1 --> Retry
    Service2 --> Retry
    Service3 --> Retry
    
    Retry --> CircuitBreaker
    CircuitBreaker --> Timeout
    Timeout --> Fallback
    
    CircuitBreaker --> DB
    CircuitBreaker --> Cache
    CircuitBreaker --> Queue
    
    Fallback --> Cache
```

## 5. Scalability Architecture

```mermaid
graph TB
    subgraph "Load Balancer"
        Nginx[Nginx Load Balancer]
    end
    
    subgraph "Service Instances"
        Customer1[Customer Service 1]
        Customer2[Customer Service 2]
        Customer3[Customer Service 3]
        Transaction1[Transaction Service 1]
        Transaction2[Transaction Service 2]
        Transaction3[Transaction Service 3]
    end
    
    subgraph "Database Cluster"
        PrimaryDB[(Primary Database)]
        ReadReplica1[(Read Replica 1)]
        ReadReplica2[(Read Replica 2)]
    end
    
    subgraph "Cache Cluster"
        Redis1[(Redis Node 1)]
        Redis2[(Redis Node 2)]
        Redis3[(Redis Node 3)]
    end
    
    Nginx --> Customer1
    Nginx --> Customer2
    Nginx --> Customer3
    Nginx --> Transaction1
    Nginx --> Transaction2
    Nginx --> Transaction3
    
    Customer1 --> PrimaryDB
    Customer2 --> ReadReplica1
    Customer3 --> ReadReplica2
    
    Transaction1 --> Redis1
    Transaction2 --> Redis2
    Transaction3 --> Redis3
```

## 6. Security Architecture

```mermaid
graph TB
    subgraph "Security Layers"
        WAF[Web Application Firewall]
        Auth[Authentication Service]
        Authz[Authorization Service]
        Encryption[Data Encryption]
    end
    
    subgraph "API Gateway"
        Ocelot[Ocelot Gateway]
        RateLimit[Rate Limiting]
        Validation[Input Validation]
    end
    
    subgraph "Services"
        CustomerService[Customer Service]
        TransactionService[Transaction Service]
        DocumentService[Document Service]
    end
    
    subgraph "Data Layer"
        EncryptedDB[(Encrypted Database)]
        SecureCache[(Secure Cache)]
        SecureStorage[Secure File Storage]
    end
    
    WAF --> Ocelot
    Ocelot --> Auth
    Ocelot --> Authz
    Ocelot --> RateLimit
    Ocelot --> Validation
    
    Auth --> CustomerService
    Auth --> TransactionService
    Auth --> DocumentService
    
    CustomerService --> Encryption
    TransactionService --> Encryption
    DocumentService --> Encryption
    
    Encryption --> EncryptedDB
    Encryption --> SecureCache
    Encryption --> SecureStorage
```

## 7. Monitoring and Observability

```mermaid
graph TB
    subgraph "Application Layer"
        Services[Microservices]
        HealthChecks[Health Checks]
        Metrics[Custom Metrics]
    end
    
    subgraph "Collection Layer"
        Prometheus[Prometheus]
        AppInsights[Application Insights]
        Logs[Centralized Logging]
    end
    
    subgraph "Visualization Layer"
        Grafana[Grafana Dashboards]
        Alerts[Alert Manager]
        Reports[Custom Reports]
    end
    
    subgraph "Infrastructure Monitoring"
        NodeExporter[Node Exporter]
        DatabaseExporter[Database Exporter]
        RedisExporter[Redis Exporter]
    end
    
    Services --> HealthChecks
    Services --> Metrics
    Services --> Logs
    
    HealthChecks --> Prometheus
    Metrics --> Prometheus
    Logs --> AppInsights
    
    NodeExporter --> Prometheus
    DatabaseExporter --> Prometheus
    RedisExporter --> Prometheus
    
    Prometheus --> Grafana
    Prometheus --> Alerts
    AppInsights --> Reports
```

## 8. Event-Driven Architecture

```mermaid
graph LR
    subgraph "Event Producers"
        CustomerService[Customer Service]
        TransactionService[Transaction Service]
        DocumentService[Document Service]
    end
    
    subgraph "Message Broker"
        RabbitMQ[RabbitMQ Cluster]
        Exchange[Exchange]
        Queue1[Customer Events Queue]
        Queue2[Transaction Events Queue]
        Queue3[Document Events Queue]
    end
    
    subgraph "Event Consumers"
        NotificationService[Notification Service]
        AuditService[Audit Service]
        AnalyticsService[Analytics Service]
        ReportingService[Reporting Service]
    end
    
    CustomerService --> Exchange
    TransactionService --> Exchange
    DocumentService --> Exchange
    
    Exchange --> Queue1
    Exchange --> Queue2
    Exchange --> Queue3
    
    Queue1 --> NotificationService
    Queue1 --> AuditService
    
    Queue2 --> AnalyticsService
    Queue2 --> AuditService
    
    Queue3 --> ReportingService
    Queue3 --> AuditService
```

## 9. Data Partitioning Strategy

```mermaid
graph TB
    subgraph "Customer Data Partitioning"
        CustomerPartition1[Partition 1: 2024 Q1]
        CustomerPartition2[Partition 2: 2024 Q2]
        CustomerPartition3[Partition 3: 2024 Q3]
        CustomerPartition4[Partition 4: 2024 Q4]
    end
    
    subgraph "Transaction Data Partitioning"
        TransactionHash1[Hash Partition 1]
        TransactionHash2[Hash Partition 2]
        TransactionHash3[Hash Partition 3]
        TransactionHash4[Hash Partition 4]
    end
    
    subgraph "Document Data Partitioning"
        DocumentIdentity[Identity Documents]
        DocumentIncome[Income Documents]
        DocumentProperty[Property Documents]
        DocumentOther[Other Documents]
    end
    
    subgraph "Archive Strategy"
        ActiveData[Active Data]
        ArchiveData[Archive Data]
        ColdStorage[Cold Storage]
    end
    
    CustomerPartition1 --> ActiveData
    CustomerPartition2 --> ActiveData
    CustomerPartition3 --> ActiveData
    CustomerPartition4 --> ActiveData
    
    TransactionHash1 --> ActiveData
    TransactionHash2 --> ActiveData
    TransactionHash3 --> ActiveData
    TransactionHash4 --> ActiveData
    
    DocumentIdentity --> ActiveData
    DocumentIncome --> ActiveData
    DocumentProperty --> ActiveData
    DocumentOther --> ActiveData
    
    ActiveData --> ArchiveData
    ArchiveData --> ColdStorage
```

## 10. Deployment Architecture

```mermaid
graph TB
    subgraph "Development Environment"
        DevServices[Development Services]
        DevDB[(Development DB)]
        DevCache[(Development Cache)]
    end
    
    subgraph "Staging Environment"
        StagingServices[Staging Services]
        StagingDB[(Staging DB)]
        StagingCache[(Staging Cache)]
    end
    
    subgraph "Production Environment"
        ProdServices[Production Services]
        ProdDB[(Production DB)]
        ProdCache[(Production Cache)]
        ProdQueue[Production Queue]
    end
    
    subgraph "CI/CD Pipeline"
        Build[Build Process]
        Test[Automated Tests]
        Deploy[Deployment]
        Monitor[Monitoring]
    end
    
    DevServices --> Build
    Build --> Test
    Test --> StagingServices
    StagingServices --> Deploy
    Deploy --> ProdServices
    
    ProdServices --> Monitor
    Monitor --> ProdDB
    Monitor --> ProdCache
    Monitor --> ProdQueue
```

These architecture diagrams provide a comprehensive visual representation of the Bank Platform's design, showing the relationships between components, data flow, security layers, monitoring, and deployment strategies. Each diagram focuses on a specific aspect of the architecture to provide clear understanding of the system's design and implementation approach.
