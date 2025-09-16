# Bank Platform - On-Premise Backend Architecture

## Overview

This repository contains a comprehensive on-premise backend architecture for a scalable, fault-tolerant, and efficient banking platform. The system is designed to handle millions of customer profiles, transaction events, and loan documents while maintaining high performance and reliability.

## 🏗️ Architecture

The platform follows a microservices architecture with the following key components:

- **Customer Service**: Manages customer profiles and photo uploads
- **Transaction Service**: Handles banking transactions with event publishing
- **Document Service**: Processes loan document uploads and validation
- **API Gateway**: Centralized routing and load balancing (Ocelot)
- **Message Queue**: Event-driven communication (RabbitMQ)
- **Cache Layer**: High-performance caching (Redis)
- **Database**: Enterprise-grade data storage (Oracle)

## 📋 Business Requirements

### 1. Customer Profile Management
- ✅ Profile picture uploads with metadata extraction
- ✅ Customer information management (name, contact details)
- ✅ Secure photo storage with internal URL generation
- ✅ Photo metadata processing (size, format)

### 2. Bank Transaction Events
- ✅ Transaction event storage (deposit, withdrawal, transfer)
- ✅ Event-driven processing for notifications and audits
- ✅ High-throughput transaction processing
- ✅ Real-time transaction caching

### 3. Document Upload for Loan Applications
- ✅ Document upload with binary payload support
- ✅ Document validation (format, size, type)
- ✅ Secure storage with retrievable URLs
- ✅ Document processing pipeline with OCR capabilities

## 🛠️ Technology Stack

- **.NET 8.0**: Modern, high-performance framework
- **Oracle Database**: Enterprise-grade data storage
- **RabbitMQ**: Reliable message queuing
- **Redis**: High-performance caching
- **Ocelot**: API Gateway for microservices
- **Docker**: Containerization and deployment
- **Entity Framework Core**: ORM with Oracle provider
- **Polly**: Resilience and fault tolerance
- **FluentValidation**: Input validation
- **AutoMapper**: Object mapping

## 📁 Project Structure

```
BankPlatform/
├── CustomerService.API/          # Customer service API
├── CustomerService.Application/   # Customer business logic
├── CustomerService.Core/         # Customer domain models
├── CustomerService.Infrastructure/ # Customer data access
├── DocumentService.API/          # Document service API
├── DocumentService.Application/   # Document business logic
├── DocumentService.Core/         # Document domain models
├── DocumentService.Infrastructure/ # Document data access
├── TransactionService.API/       # Transaction service API
├── TransactionService.Application/ # Transaction business logic
├── TransactionService.Core/      # Transaction domain models
├── TransactionService.Infrastructure/ # Transaction data access
└── Documentation/               # Architecture documentation
```

## 🚀 Quick Start

### Prerequisites

- .NET 8.0 SDK
- Docker Desktop
- Oracle Database (or Docker container)
- Redis (or Docker container)
- RabbitMQ (or Docker container)

### Installation

1. **Clone the repository**
   ```bash
   git clone <repository-url>
   cd BankPlatform
   ```

2. **Install Docker** (if not already installed)
   ```bash
   # On macOS
   brew install --cask docker
   
   # Start Docker Desktop
   open -a Docker
   ```

3. **Set up infrastructure**
   ```bash
   # Start required services
   docker-compose up -d oracle redis rabbitmq
   ```

4. **Build and run services**
   ```bash
   # Build all projects
   dotnet build
   
   # Run individual services
   dotnet run --project CustomerService.API
   dotnet run --project TransactionService.API
   dotnet run --project DocumentService.API
   ```

## 📊 Key Features

### Scalability
- **Horizontal Scaling**: Load balancing across multiple service instances
- **Database Partitioning**: Optimized for millions of rows
- **Redis Clustering**: High-performance caching cluster
- **RabbitMQ Clustering**: Reliable message queuing

### Fault Tolerance
- **Circuit Breakers**: Prevent cascade failures
- **Retry Policies**: Exponential backoff with jitter
- **Health Checks**: Comprehensive service monitoring
- **Graceful Degradation**: Fallback mechanisms

### Performance
- **Read-Optimized Models**: Denormalized entities for fast queries
- **Multi-Level Caching**: Memory + Redis + Database
- **Materialized Views**: Pre-computed analytics
- **Connection Pooling**: Optimized database connections

### Security
- **Data Encryption**: Transparent Data Encryption (TDE)
- **Row-Level Security**: Fine-grained access control
- **Input Validation**: Comprehensive data validation
- **Audit Logging**: Complete audit trails

## 📈 Performance Characteristics

- **Response Time**: < 200ms for 95% of API calls
- **Throughput**: > 10,000 transactions per second
- **Availability**: 99.9% uptime target
- **Error Rate**: < 0.1% error rate
- **Cache Hit Rate**: > 90% cache hit rate

## 🔧 Configuration

### Database Connection
```json
{
  "ConnectionStrings": {
    "Oracle": "Data Source=localhost:1521/XE;User Id=bank_user;Password=bank_password;Pooling=true;Min Pool Size=5;Max Pool Size=100;"
  }
}
```

### Redis Configuration
```json
{
  "Redis": {
    "ConnectionString": "localhost:6379",
    "Database": 0,
    "KeyPrefix": "bank:",
    "DefaultExpiration": "01:00:00"
  }
}
```

### RabbitMQ Configuration
```json
{
  "RabbitMQ": {
    "Host": "localhost",
    "User": "admin",
    "Password": "admin123",
    "VirtualHost": "/"
  }
}
```

## 📚 Documentation

- [Architecture Analysis](ARCHITECTURE_ANALYSIS.md) - Current implementation analysis
- [Data Storage Design](DATA_STORAGE_DESIGN.md) - Database schema and optimization
- [Sequence Diagrams](SEQUENCE_DIAGRAMS.md) - Key workflow diagrams
- [Fault Tolerance & Scalability](FAULT_TOLERANCE_SCALABILITY.md) - Resilience patterns
- [Read-Optimized Model](READ_OPTIMIZED_MODEL.md) - Performance optimization
- [Comprehensive Design Summary](COMPREHENSIVE_DESIGN_SUMMARY.md) - Complete design justification
- [Architecture Diagrams](ARCHITECTURE_DIAGRAM.md) - Visual architecture representation

## 🧪 Testing

### Unit Tests
```bash
dotnet test
```

### Integration Tests
```bash
dotnet test --filter Category=Integration
```

### Load Testing
```bash
# Using Apache Bench
ab -n 10000 -c 100 http://localhost:5000/api/customers

# Using Artillery
artillery run load-test.yml
```

## 📊 Monitoring

### Health Checks
- **Customer Service**: `http://localhost:5001/health`
- **Transaction Service**: `http://localhost:5002/health`
- **Document Service**: `http://localhost:5003/health`

### Metrics
- **Prometheus**: `http://localhost:9090`
- **Grafana**: `http://localhost:3000`
- **Application Insights**: Integrated telemetry

### Logging
- **Structured Logging**: JSON format with correlation IDs
- **Centralized Logging**: ELK stack integration
- **Audit Logging**: Complete audit trails

## 🚀 Deployment

### Docker Deployment
```bash
# Build and run with Docker Compose
docker-compose up -d

# Scale services
docker-compose up -d --scale customer-service=3 --scale transaction-service=3
```

### Kubernetes Deployment
```bash
# Apply Kubernetes manifests
kubectl apply -f k8s/

# Check deployment status
kubectl get pods
kubectl get services
```

## 🔒 Security

### Authentication
- JWT token-based authentication
- Role-based access control (RBAC)
- API key management

### Data Protection
- Encryption at rest (TDE)
- Encryption in transit (TLS)
- Row-level security policies

### Compliance
- Audit logging for compliance
- Data retention policies
- Privacy controls

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests
5. Submit a pull request
