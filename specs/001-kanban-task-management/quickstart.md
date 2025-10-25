# Quick Start Guide: Taskify Kanban Management System

**Date**: 2025-10-24
**Technology Stack**: .NET 8 + Aspire + Blazor Server + PostgreSQL + SignalR

## Prerequisites

### Development Environment

1. **.NET 8.0 SDK** (Latest LTS version)
   ```bash
   # Verify installation
   dotnet --version
   ```

2. **Visual Studio 2022** (17.8+) or **VS Code** with C# Dev Kit extension

3. **Docker Desktop** (for PostgreSQL container)
   ```bash
   # Verify installation
   docker --version
   docker-compose --version
   ```

4. **Node.js 18+** (for frontend tooling if needed)
   ```bash
   # Verify installation
   node --version
   npm --version
   ```

### Required Tools

- **Git** for version control
- **PostgreSQL Client** (pgAdmin, DBeaver, or psql) for database management
- **Postman** or similar for API testing

## Project Setup

### 1. Clone and Initialize

```bash
# Clone the repository
git clone <repository-url>
cd taskify

# Create feature branch
git checkout -b 001-kanban-task-management

# Restore NuGet packages
dotnet restore
```

### 2. Database Setup

#### Option A: Docker PostgreSQL (Recommended)

```bash
# Create docker-compose.yml for local development
cat > docker-compose.yml << 'EOF'
version: '3.8'
services:
  postgres:
    image: postgres:15-alpine
    container_name: taskify-postgres
    environment:
      POSTGRES_DB: TaskifyDb
      POSTGRES_USER: taskify_user
      POSTGRES_PASSWORD: taskify_password
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U taskify_user -d TaskifyDb"]
      interval: 10s
      timeout: 5s
      retries: 5

volumes:
  postgres_data:
EOF

# Start PostgreSQL container
docker-compose up -d

# Wait for database to be ready
docker-compose logs -f postgres
```

#### Option B: Local PostgreSQL Installation

1. Install PostgreSQL 15+ locally
2. Create database and user:
   ```sql
   CREATE DATABASE TaskifyDb;
   CREATE USER taskify_user WITH PASSWORD 'taskify_password';
   GRANT ALL PRIVILEGES ON DATABASE TaskifyDb TO taskify_user;
   ```

### 3. Configuration Setup

#### Create appsettings.Development.json

```json
{
  "ConnectionStrings": {
    "TaskifyDb": "Host=localhost;Port=5432;Database=TaskifyDb;Username=taskify_user;Password=taskify_password"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Information"
    }
  },
  "Aspire": {
    "Defaults": {
      "Redis": {
        "ConnectionString": "localhost:6379"
      }
    }
  }
}
```

#### Create User Secrets

```bash
# Navigate to API project
cd Taskify.Api

# Set user secrets
dotnet user-secrets set "Jwt:SecretKey" "your-super-secret-jwt-key-here"
dotnet user-secrets set "Jwt:Issuer" "Taskify"
dotnet user-secrets set "Jwt:Audience" "TaskifyUsers"
dotnet user-secrets set "Jwt:ExpiryMinutes" "60"
```

### 4. Database Migrations

```bash
# Navigate to API project
cd Taskify.Api

# Create initial migration
dotnet ef migrations add InitialCreate

# Apply migration to database
dotnet ef database update

# Seed initial data
dotnet run --seed-data
```

## Running the Application

### Method 1: Using .NET Aspire AppHost (Recommended)

```bash
# Navigate to AppHost project
cd Aspire.AppHost

# Run the orchestration host
dotnet run
```

This will automatically:
- Start PostgreSQL if using Docker
- Start all configured services
- Open dashboard at http://localhost:7321
- Launch web application at http://localhost:5001

### Method 2: Manual Service Startup

```bash
# Terminal 1: Start API
cd Taskify.Api
dotnet run

# Terminal 2: Start Web App
cd Taskify.Web
dotnet run
```

## Application Access Points

### Web Application
- **URL**: http://localhost:5001
- **User Selection**: Choose from 5 predefined users (1 PM, 4 Engineers)
- **Projects**: 3 sample projects with pre-populated tasks

### API Documentation
- **Swagger UI**: http://localhost:5001/swagger
- **OpenAPI Spec**: http://localhost:5001/swagger/v1/swagger.json

### Aspire Dashboard
- **Dashboard**: http://localhost:7321
- **Logs**: Real-time application logs
- **Health Checks**: Service health monitoring
- **Traces**: Distributed tracing for requests

### Database Access
- **Host**: localhost:5432
- **Database**: TaskifyDb
- **Username**: taskify_user
- **Password**: taskify_password

## Development Workflow

### 1. Making Changes

```bash
# Create feature branch for your changes
git checkout -b feature/your-feature-name

# Make your changes
# ...

# Run tests
dotnet test

# Build and run
dotnet run --project Aspire.AppHost
```

### 2. Database Changes

```bash
# After modifying entities
cd Taskify.Api

# Create new migration
dotnet ef migrations add YourChangeName

# Apply migration
dotnet ef database update
```

### 3. Testing

#### Unit Tests
```bash
# Run all unit tests
dotnet test Taskify.UnitTests

# Run with coverage
dotnet test Taskify.UnitTests --collect:"XPlat Code Coverage"
```

#### Integration Tests
```bash
# Run integration tests
dotnet test Taskify.IntegrationTests
```

#### End-to-End Tests
```bash
# Install Playwright (first time only)
cd Taskify.EndToEndTests
npx playwright install

# Run E2E tests
dotnet test
```

### 4. Code Quality

```bash
# Format code
dotnet format

# Analyze for issues
dotnet build -c Release --no-restore

# Run static analysis (if configured)
dotnet tool run sonarscanner begin /k:taskify
dotnet build
dotnet tool run sonarscanner end
```

## Common Development Tasks

### Adding New API Endpoints

1. Create request/response DTOs in `Taskify.Shared/Models/DTOs/`
2. Add controller method in `Taskify.Api/Controllers/`
3. Implement service method in `Taskify.Api/Services/`
4. Add unit tests for the service layer
5. Add integration tests for the API endpoint

### Adding New Blazor Components

1. Create component in `Taskify.Web/Components/`
2. Add routing in `Taskify.Web/App.razor`
3. Register services in `Taskify.Web/Program.cs`
4. Add unit tests for component logic
5. Test component in browser

### Database Schema Changes

1. Update entity classes in `Taskify.Shared/Models/`
2. Create and apply EF Core migration
3. Update any related DTOs
4. Add/update tests
5. Update API documentation if needed

### SignalR Real-time Features

1. Add method to `KanbanHub.cs`
2. Update client-side JavaScript/TypeScript
3. Add server-side event broadcasting
4. Test with multiple browser sessions

## Troubleshooting

### Common Issues

#### Database Connection Errors
```bash
# Check PostgreSQL container status
docker-compose ps

# View database logs
docker-compose logs postgres

# Test connection manually
psql -h localhost -p 5432 -U taskify_user -d TaskifyDb
```

#### Port Conflicts
```bash
# Check what's using ports
netstat -an | grep :5001
netstat -an | grep :7321

# Kill processes if needed
sudo kill -9 <process-id>
```

#### Build Errors
```bash
# Clean and rebuild
dotnet clean
dotnet restore
dotnet build

# Clear NuGet cache if needed
dotnet nuget locals all --clear
dotnet restore
```

#### Migration Issues
```bash
# Reset database (will lose all data)
dotnet ef database drop
dotnet ef database update

# Or rollback to specific migration
dotnet ef database update PreviousMigrationName
```

### Performance Optimization

#### Database Performance
```sql
-- Check slow queries
SELECT query, mean_time, calls
FROM pg_stat_statements
ORDER BY mean_time DESC
LIMIT 10;

-- Check indexes
SELECT schemaname, tablename, attname, n_distinct, correlation
FROM pg_stats
WHERE tablename = 'tasks';
```

#### Application Performance
- Use Aspire dashboard to monitor memory and CPU usage
- Check SignalR connection count and message rates
- Monitor database connection pool usage

## Production Deployment

### Docker Deployment

```bash
# Build Docker image
docker build -t taskify:latest .

# Run with production settings
docker run -d \
  --name taskify-app \
  -p 80:8080 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  -e ConnectionStrings__TaskifyDb=<production-connection-string> \
  taskify:latest
```

### Kubernetes Deployment

```yaml
# k8s-deployment.yaml example
apiVersion: apps/v1
kind: Deployment
metadata:
  name: taskify-api
spec:
  replicas: 3
  selector:
    matchLabels:
      app: taskify-api
  template:
    metadata:
      labels:
        app: taskify-api
    spec:
      containers:
      - name: taskify-api
        image: taskify:latest
        ports:
        - containerPort: 8080
        env:
        - name: ConnectionStrings__TaskifyDb
          valueFrom:
            secretKeyRef:
              name: taskify-secrets
              key: database-connection-string
```

## Environment Variables

### Development
- `ASPNETCORE_ENVIRONMENT=Development`
- `ConnectionStrings__TaskifyDb=Host=localhost;Port=5432;...`

### Production
- `ASPNETCORE_ENVIRONMENT=Production`
- `ConnectionStrings__TaskifyDb=<production-db-connection>`
- `Jwt__SecretKey=<production-jwt-secret>`
- `ASPNETCORE_URLS=http://+:8080`

## Monitoring and Logging

### Application Logs
```bash
# View live logs
docker-compose logs -f taskify-api

# Filter by log level
docker-compose logs taskify-api | grep ERROR
```

### Health Checks
```bash
# Check API health
curl http://localhost:5001/health

# Check detailed health
curl http://localhost:5001/health/detailed
```

### Metrics
- Access Prometheus metrics at http://localhost:5001/metrics
- View Grafana dashboard at http://localhost:3000 (if configured)

## Next Steps

1. **Explore the codebase** - Read through the project structure and understand the architecture
2. **Run the tests** - Ensure all tests pass before making changes
3. **Review the API** - Use Swagger UI to explore available endpoints
4. **Make your first change** - Try adding a small feature or fixing a bug
5. **Contribute** - Follow the contribution guidelines and submit a pull request

## Support

- **Documentation**: Check `/docs` directory for detailed guides
- **Issues**: Report bugs and request features in the issue tracker
- **Discussions**: Join technical discussions in the repository discussions
- **Wiki**: Additional guides and best practices in the project wiki