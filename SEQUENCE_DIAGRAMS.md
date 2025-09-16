# Sequence Diagrams for Bank Platform Workflows

## 1. Customer Profile Upload Workflow

### Overview
This sequence diagram shows the complete flow from Angular frontend to backend for uploading customer photos and metadata.

```mermaid
sequenceDiagram
    participant Angular as Angular Frontend
    participant Gateway as Ocelot API Gateway
    participant CustomerAPI as Customer Service API
    participant CustomerApp as Customer Application
    participant FileService as File Upload Service
    participant MetaService as File Metadata Service
    participant CustomerRepo as Customer Repository
    participant Oracle as Oracle Database
    participant FileStorage as File Storage

    Angular->>Gateway: POST /api/customers (multipart/form-data)
    Note over Angular,Gateway: FormData with photo + metadata
    
    Gateway->>CustomerAPI: Route to Customer Service
    Note over Gateway,CustomerAPI: Load balancing & routing
    
    CustomerAPI->>CustomerApp: CreateAsync(CreateCustomerDto)
    Note over CustomerAPI,CustomerApp: DTO validation
    
    CustomerApp->>CustomerApp: Validate input data
    Note over CustomerApp: FluentValidation
    
    alt Photo provided
        CustomerApp->>FileService: SaveCustomerPhotoAsync(photo)
        FileService->>FileStorage: Save file to storage
        FileStorage-->>FileService: Return file path
        FileService-->>CustomerApp: UploadResult (URL, path)
        
        CustomerApp->>MetaService: Extract(photo)
        MetaService-->>CustomerApp: FileMetadata (size, format)
        
        CustomerApp->>CustomerApp: Map DTO to Entity
        Note over CustomerApp: Set ImageUrl, ImageFormat, ImageSize
    end
    
    CustomerApp->>CustomerRepo: CreateAsync(customer)
    CustomerRepo->>Oracle: INSERT INTO CUSTOMERS
    Oracle-->>CustomerRepo: Customer ID
    CustomerRepo-->>CustomerApp: Customer ID
    
    CustomerApp-->>CustomerAPI: Customer ID
    CustomerAPI-->>Gateway: 201 Created with ID
    Gateway-->>Angular: 201 Created with ID
    
    Note over Angular: Display success message
    Note over Angular: Update UI with customer data
```

## 2. Transaction Event Logging Workflow

### Overview
This sequence diagram shows the flow from event source (ATM/Mobile App) to RabbitMQ and Oracle for event storage.

```mermaid
sequenceDiagram
    participant ATM as ATM/Mobile App
    participant Gateway as Ocelot API Gateway
    participant TransactionAPI as Transaction Service API
    participant TransactionApp as Transaction Application
    participant Validator as FluentValidator
    participant TransactionRepo as Transaction Repository
    participant Oracle as Oracle Database
    participant RabbitMQ as RabbitMQ
    participant Redis as Redis Cache
    participant EventConsumer as Event Consumer Service
    participant NotificationService as Notification Service
    participant AuditService as Audit Service

    ATM->>Gateway: POST /api/transactions
    Note over ATM,Gateway: Transaction data (amount, type, customer_id)
    
    Gateway->>TransactionAPI: Route to Transaction Service
    Note over Gateway,TransactionAPI: Load balancing & routing
    
    TransactionAPI->>TransactionApp: CreateAsync(CreateTransactionDto)
    
    TransactionApp->>Validator: ValidateAndThrowAsync(dto)
    Validator-->>TransactionApp: Validation result
    
    TransactionApp->>TransactionApp: Map DTO to Transaction Entity
    Note over TransactionApp: Set CreatedAt, generate ID
    
    TransactionApp->>TransactionRepo: CreateAsync(transaction)
    Note over TransactionApp,TransactionRepo: Circuit breaker & retry policy
    
    TransactionRepo->>Oracle: INSERT INTO TRANSACTIONS
    Oracle-->>TransactionRepo: Transaction ID
    TransactionRepo-->>TransactionApp: Transaction ID
    
    TransactionApp->>TransactionApp: Create TransactionCreateEvent
    Note over TransactionApp: Event with transaction details
    
    TransactionApp->>RabbitMQ: Publish to transaction.events queue
    Note over TransactionApp,RabbitMQ: Retry policy for reliability
    
    TransactionApp->>Redis: Cache transaction data
    Note over TransactionApp,Redis: Sorted set by customer_id
    
    TransactionApp-->>TransactionAPI: Transaction ID
    TransactionAPI-->>Gateway: 201 Created with ID
    Gateway-->>ATM: 201 Created with ID
    
    Note over ATM: Display transaction confirmation
    
    par Event Processing
        RabbitMQ->>EventConsumer: Consume TransactionCreateEvent
        EventConsumer->>NotificationService: Send notification
        EventConsumer->>AuditService: Log audit trail
        EventConsumer->>EventConsumer: Mark event as processed
    end
```

## 3. Document Upload Workflow

### Overview
This sequence diagram shows the process for uploading loan documents, including validation and storage.

```mermaid
sequenceDiagram
    participant Angular as Angular Frontend
    participant Gateway as Ocelot API Gateway
    participant DocumentAPI as Document Service API
    participant DocumentApp as Document Application
    participant Validator as Document Validator
    participant FileStorage as File Storage Provider
    participant DocumentRepo as Document Repository
    participant Oracle as Oracle Database
    participant ProcessingQueue as Document Processing Queue
    participant OCRService as OCR Service
    participant ValidationService as Document Validation Service

    Angular->>Gateway: POST /api/documents/upload
    Note over Angular,Gateway: Binary payload + metadata
    
    Gateway->>DocumentAPI: Route to Document Service
    Note over Gateway,DocumentAPI: Load balancing & routing
    
    DocumentAPI->>DocumentApp: UploadDocumentAsync(UploadDocumentDto)
    
    DocumentApp->>Validator: Validate document
    Note over DocumentApp,Validator: Format, size, type validation
    
    alt Validation fails
        Validator-->>DocumentApp: Validation error
        DocumentApp-->>DocumentAPI: 400 Bad Request
        DocumentAPI-->>Gateway: 400 Bad Request
        Gateway-->>Angular: 400 Bad Request
        Note over Angular: Display error message
    else Validation passes
        DocumentApp->>FileStorage: SaveFileAsync(fileBytes, fileName)
        FileStorage-->>DocumentApp: File path
        
        DocumentApp->>DocumentApp: Create Document entity
        Note over DocumentApp: Set metadata, timestamps
        
        DocumentApp->>DocumentRepo: CreateAsync(document)
        DocumentRepo->>Oracle: INSERT INTO DOCUMENTS
        Oracle-->>DocumentRepo: Document ID
        DocumentRepo-->>DocumentApp: Document ID
        
        DocumentApp->>ProcessingQueue: Add to processing queue
        Note over DocumentApp,ProcessingQueue: OCR, validation tasks
        
        DocumentApp-->>DocumentAPI: DocumentResponseDto
        DocumentAPI-->>Gateway: 201 Created with document data
        Gateway-->>Angular: 201 Created with document data
        
        Note over Angular: Display success message
        Note over Angular: Update document list
        
        par Background Processing
            ProcessingQueue->>OCRService: Process document for text extraction
            OCRService-->>ProcessingQueue: OCR results
            
            ProcessingQueue->>ValidationService: Validate document content
            ValidationService-->>ProcessingQueue: Validation results
            
            ProcessingQueue->>DocumentRepo: Update document metadata
            DocumentRepo->>Oracle: UPDATE DOCUMENTS SET metadata
        end
    end
```

## 4. Cross-Service Communication Workflow

### Overview
This sequence diagram shows how services communicate for complex operations that span multiple microservices.

```mermaid
sequenceDiagram
    participant Client as Client Application
    participant Gateway as Ocelot API Gateway
    participant CustomerAPI as Customer Service
    participant TransactionAPI as Transaction Service
    participant DocumentAPI as Document Service
    participant EventBus as Event Bus (RabbitMQ)
    participant Cache as Redis Cache
    participant Database as Oracle Database

    Client->>Gateway: GET /api/customers/{id}/summary
    Note over Client,Gateway: Request customer summary
    
    Gateway->>CustomerAPI: GET /customers/{id}
    CustomerAPI->>Database: SELECT customer data
    Database-->>CustomerAPI: Customer data
    CustomerAPI-->>Gateway: Customer data
    
    Gateway->>TransactionAPI: GET /transactions/customer/{id}
    TransactionAPI->>Cache: Check Redis cache
    alt Cache hit
        Cache-->>TransactionAPI: Cached transactions
    else Cache miss
        TransactionAPI->>Database: SELECT transactions
        Database-->>TransactionAPI: Transaction data
        TransactionAPI->>Cache: Store in cache
    end
    TransactionAPI-->>Gateway: Transaction summary
    
    Gateway->>DocumentAPI: GET /documents/customer/{id}
    DocumentAPI->>Database: SELECT documents
    Database-->>DocumentAPI: Document data
    DocumentAPI-->>Gateway: Document summary
    
    Gateway->>Gateway: Aggregate data from all services
    Gateway-->>Client: Complete customer summary
    
    Note over Client: Display comprehensive customer view
    
    par Event Publishing
        TransactionAPI->>EventBus: Publish CustomerSummaryRequested event
        EventBus->>CustomerAPI: Notify summary request
        CustomerAPI->>Database: Log access for audit
    end
```

## 5. Error Handling and Retry Workflow

### Overview
This sequence diagram shows the fault tolerance mechanisms including retry policies and circuit breakers.

```mermaid
sequenceDiagram
    participant Client as Client
    participant Gateway as API Gateway
    participant Service as Microservice
    participant Database as Oracle Database
    participant CircuitBreaker as Circuit Breaker
    participant RetryPolicy as Retry Policy
    participant FallbackService as Fallback Service

    Client->>Gateway: API Request
    Gateway->>Service: Forward request
    
    Service->>CircuitBreaker: Check circuit state
    alt Circuit Closed (Normal)
        Service->>RetryPolicy: Execute with retry
        RetryPolicy->>Database: Database operation
        
        alt Success
            Database-->>RetryPolicy: Success response
            RetryPolicy-->>Service: Success
            Service-->>Gateway: Success response
            Gateway-->>Client: Success response
        else Database Error
            Database-->>RetryPolicy: Error response
            RetryPolicy->>RetryPolicy: Retry attempt 1
            RetryPolicy->>Database: Retry database operation
            
            alt Retry Success
                Database-->>RetryPolicy: Success response
                RetryPolicy-->>Service: Success
                Service-->>Gateway: Success response
                Gateway-->>Client: Success response
            else Retry Failed
                RetryPolicy-->>Service: Final failure
                Service->>FallbackService: Execute fallback
                FallbackService-->>Service: Fallback response
                Service-->>Gateway: Fallback response
                Gateway-->>Client: Fallback response
            end
        end
        
    else Circuit Open (Failing)
        CircuitBreaker-->>Service: Circuit open error
        Service->>FallbackService: Immediate fallback
        FallbackService-->>Service: Fallback response
        Service-->>Gateway: Fallback response
        Gateway-->>Client: Fallback response
        Note over Client: Service temporarily unavailable
    end
    
    Note over CircuitBreaker: Monitor failure rate
    Note over CircuitBreaker: Open circuit if threshold exceeded
    Note over CircuitBreaker: Half-open for testing recovery
```

## 6. Real-time Transaction Processing Workflow

### Overview
This sequence diagram shows real-time transaction processing with event-driven architecture.

```mermaid
sequenceDiagram
    participant ATM as ATM Terminal
    participant Gateway as API Gateway
    participant TransactionAPI as Transaction Service
    participant EventBus as RabbitMQ
    participant TransactionProcessor as Transaction Processor
    participant RiskEngine as Risk Assessment Engine
    participant FraudDetection as Fraud Detection Service
    participant NotificationService as Notification Service
    participant AuditService as Audit Service
    participant Database as Oracle Database

    ATM->>Gateway: POST /api/transactions (real-time)
    Gateway->>TransactionAPI: Route transaction
    
    TransactionAPI->>TransactionAPI: Validate transaction
    TransactionAPI->>EventBus: Publish TransactionInitiated event
    
    EventBus->>TransactionProcessor: Consume event
    TransactionProcessor->>RiskEngine: Assess transaction risk
    RiskEngine-->>TransactionProcessor: Risk score
    
    TransactionProcessor->>FraudDetection: Check for fraud patterns
    FraudDetection-->>TransactionProcessor: Fraud assessment
    
    alt Risk/Fraud detected
        TransactionProcessor->>EventBus: Publish TransactionRejected event
        EventBus->>NotificationService: Send rejection notification
        EventBus->>AuditService: Log rejection reason
        TransactionProcessor-->>TransactionAPI: Rejection response
        TransactionAPI-->>Gateway: 400 Bad Request
        Gateway-->>ATM: Transaction rejected
    else Transaction approved
        TransactionProcessor->>Database: Process transaction
        Database-->>TransactionProcessor: Transaction ID
        
        TransactionProcessor->>EventBus: Publish TransactionCompleted event
        EventBus->>NotificationService: Send success notification
        EventBus->>AuditService: Log transaction completion
        
        TransactionProcessor-->>TransactionAPI: Success response
        TransactionAPI-->>Gateway: 201 Created
        Gateway-->>ATM: Transaction successful
        
        Note over ATM: Dispense cash/update balance
    end
    
    par Background Processing
        EventBus->>AuditService: Log all events
        EventBus->>NotificationService: Send notifications
        EventBus->>RiskEngine: Update risk models
    end
```

These sequence diagrams provide a comprehensive view of the key workflows in the bank platform, showing the interaction between different components and the flow of data through the system. They demonstrate the event-driven architecture, fault tolerance mechanisms, and real-time processing capabilities of the platform.
