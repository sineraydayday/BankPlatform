#!/bin/bash

# Bank Platform Development Startup Script

echo "🏦 Starting Bank Platform Development Environment..."

# Check if Docker is running
if ! docker info > /dev/null 2>&1; then
    echo "❌ Docker is not running. Please start Docker Desktop first."
    exit 1
fi

echo "✅ Docker is running"

# Create logs directory
mkdir -p logs

# Start infrastructure services
echo "🚀 Starting infrastructure services..."
docker-compose up -d oracle redis rabbitmq prometheus grafana

# Wait for Oracle to be ready
echo "⏳ Waiting for Oracle database to be ready..."
timeout=300
counter=0
while ! docker-compose exec oracle sqlplus -L system/OraclePassword123@//localhost:1521/XE @/dev/null > /dev/null 2>&1; do
    if [ $counter -ge $timeout ]; then
        echo "❌ Oracle database failed to start within $timeout seconds"
        exit 1
    fi
    echo "⏳ Waiting for Oracle... ($counter/$timeout)"
    sleep 5
    counter=$((counter + 5))
done

echo "✅ Oracle database is ready"

# Wait for Redis to be ready
echo "⏳ Waiting for Redis to be ready..."
timeout=60
counter=0
while ! docker-compose exec redis redis-cli ping > /dev/null 2>&1; do
    if [ $counter -ge $timeout ]; then
        echo "❌ Redis failed to start within $timeout seconds"
        exit 1
    fi
    echo "⏳ Waiting for Redis... ($counter/$timeout)"
    sleep 2
    counter=$((counter + 2))
done

echo "✅ Redis is ready"

# Wait for RabbitMQ to be ready
echo "⏳ Waiting for RabbitMQ to be ready..."
timeout=60
counter=0
while ! docker-compose exec rabbitmq rabbitmq-diagnostics ping > /dev/null 2>&1; do
    if [ $counter -ge $timeout ]; then
        echo "❌ RabbitMQ failed to start within $timeout seconds"
        exit 1
    fi
    echo "⏳ Waiting for RabbitMQ... ($counter/$timeout)"
    sleep 2
    counter=$((counter + 2))
done

echo "✅ RabbitMQ is ready"

# Build and start microservices
echo "🔨 Building microservices..."
dotnet build

if [ $? -ne 0 ]; then
    echo "❌ Build failed"
    exit 1
fi

echo "✅ Build successful"

# Start microservices in background
echo "🚀 Starting microservices..."

# Start Customer Service
echo "Starting Customer Service..."
dotnet run --project CustomerService.API &
CUSTOMER_PID=$!

# Start Transaction Service
echo "Starting Transaction Service..."
dotnet run --project TransactionServive.API &
TRANSACTION_PID=$!

# Start Document Service
echo "Starting Document Service..."
dotnet run --project DocumentService.API &
DOCUMENT_PID=$!

# Start API Gateway
echo "Starting API Gateway..."
dotnet run --project ApiGateway &
GATEWAY_PID=$!

# Wait a moment for services to start
sleep 10

# Check if services are running
echo "🔍 Checking service health..."

# Check Customer Service
if curl -f http://localhost:5001/health > /dev/null 2>&1; then
    echo "✅ Customer Service is healthy"
else
    echo "❌ Customer Service is not responding"
fi

# Check Transaction Service
if curl -f http://localhost:5002/health > /dev/null 2>&1; then
    echo "✅ Transaction Service is healthy"
else
    echo "❌ Transaction Service is not responding"
fi

# Check Document Service
if curl -f http://localhost:5003/health > /dev/null 2>&1; then
    echo "✅ Document Service is healthy"
else
    echo "❌ Document Service is not responding"
fi

# Check API Gateway
if curl -f http://localhost:5000/health > /dev/null 2>&1; then
    echo "✅ API Gateway is healthy"
else
    echo "❌ API Gateway is not responding"
fi

echo ""
echo "🎉 Bank Platform Development Environment is ready!"
echo ""
echo "📊 Service URLs:"
echo "  API Gateway:     http://localhost:5000"
echo "  Customer Service: http://localhost:5001"
echo "  Transaction Service: http://localhost:5002"
echo "  Document Service: http://localhost:5003"
echo ""
echo "🔧 Management URLs:"
echo "  Prometheus:      http://localhost:9090"
echo "  Grafana:         http://localhost:3000 (admin/admin123)"
echo "  RabbitMQ:        http://localhost:15672 (admin/admin123)"
echo ""
echo "📚 API Documentation:"
echo "  Swagger UI:      http://localhost:5000/swagger"
echo ""
echo "🛑 To stop all services, run: ./stop-dev.sh"
echo ""

# Create a function to handle cleanup on script exit
cleanup() {
    echo ""
    echo "🛑 Stopping services..."
    
    # Kill microservice processes
    kill $CUSTOMER_PID 2>/dev/null
    kill $TRANSACTION_PID 2>/dev/null
    kill $DOCUMENT_PID 2>/dev/null
    kill $GATEWAY_PID 2>/dev/null
    
    # Stop infrastructure services
    docker-compose down
    
    echo "✅ All services stopped"
}

# Set up signal handlers
trap cleanup EXIT INT TERM

# Keep script running
echo "Press Ctrl+C to stop all services..."
wait
