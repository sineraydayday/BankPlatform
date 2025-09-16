#!/bin/bash

# Bank Platform Development Stop Script

echo "🛑 Stopping Bank Platform Development Environment..."

# Kill all dotnet processes
echo "Stopping .NET services..."
pkill -f "dotnet run"

# Stop Docker containers
echo "Stopping Docker containers..."
docker-compose down

echo "✅ All services stopped"
