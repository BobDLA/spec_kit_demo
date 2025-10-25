# Npgsql Connection Pooling in .NET Aspire: Complete Configuration Guide

**Date**: 2025-10-24
**Purpose**: Exact configuration patterns for optimal Npgsql connection pooling when PostgreSQL is orchestrated through .NET Aspire

## Overview

This guide provides the exact implementation patterns for configuring Npgsql connection pooling when PostgreSQL is managed by .NET Aspire orchestration, including specific connection string parameters, AppHost configuration, DbContext options, and monitoring strategies.

## 1. Connection String Parameters for Optimal Npgsql Pooling

### Basic Connection String Format
```csharp
// Optimal connection string for collaborative applications
Host=localhost;Port=5432;Database=taskifydb;Username=postgres;Password=yourpassword;
Pooling=true;
Minimum Pool Size=5;
Maximum Pool Size=100;
Connection Idle Lifetime=300;
Connection Pruning Interval=10;
Connection Lifetime=3600;
Timeout=30;
Command Timeout=60;
SSL Mode=Prefer;
Trust Server Certificate=false;
```

### Detailed Parameter Explanations
```csharp
// Core pooling parameters
Pooling=true                          // Enable connection pooling (default: true)
Minimum Pool Size=5                  // Minimum connections to keep ready (default: 0)
Maximum Pool Size=100                // Maximum connections in pool (default: 100)
Connection Idle Lifetime=300         // Close idle connections after 5 minutes (default: 300)
Connection Pruning Interval=10       // Check for idle connections every 10 seconds (default: 10)
Connection Lifetime=3600            // Maximum connection lifetime 1 hour (default: 3600)

// Timeout parameters
Timeout=30                           // Connection timeout in seconds (default: 15)
Command Timeout=60                   // Command timeout in seconds (default: 30)

// Security parameters
SSL Mode=Prefer                     // SSL preference (default: Prefer)
Trust Server Certificate=false       // Don't trust untrusted certificates (default: false)

// Performance monitoring
Include Error Detail=true            // Include detailed error information (default: false)
Log Parameters=true                  // Log parameter values (default: false)
```

### Environment-Specific Connection Strings
```csharp
// Development environment
var devConnectionString = "Host=localhost;Port=5432;Database=taskifydb_dev;Username=postgres;Password=devpass;" +
    "Pooling=true;Maximum Pool Size=20;Minimum Pool Size=2;Connection Idle Lifetime=180;" +
    "SSL Mode=Disable;Trust Server Certificate=true;Timeout=15;";

// Production environment
var prodConnectionString = "Host=prod-postgres.example.com;Port=5432;Database=taskifydb;Username=taskify_user;Password=${DB_PASSWORD};" +
    "Pooling=true;Maximum Pool Size=200;Minimum Pool Size=10;Connection Idle Lifetime=600;" +
    "SSL Mode=Require;Trust Server Certificate=false;Timeout=30;Connection Lifetime=7200;";
```

## 2. .NET Aspire AppHost Program.cs Configuration

### Basic PostgreSQL Resource Configuration
```csharp
// Program.cs for Aspire AppHost with PostgreSQL
using Aspire.Hosting.Lifecycle;

var builder = DistributedApplication.CreateBuilder(args);

// Add PostgreSQL server with custom parameters
var postgres = builder.AddPostgres("taskify-postgres")
    .WithEnvironment("POSTGRES_DB", "taskifydb")
    .WithEnvironment("POSTGRES_USER", "taskify_user")
    .WithPassword(builder.CreateStableSecret("postgres-password"));

// Add database resource with connection pooling configuration
var postgresDb = postgres.AddDatabase("taskify-db")
    .WithEnvironment("ConnectionStrings__taskify-db",
        "Host=taskify-postgres;Port=5432;Database=taskifydb;Username=taskify_user;Password={POSTGRES_PASSWORD};" +
        "Pooling=true;Maximum Pool Size=100;Minimum Pool Size=5;Connection Idle Lifetime=300;" +
        "SSL Mode=Prefer;Timeout=30;Command Timeout=60;");

// Add API service with PostgreSQL reference
var apiService = builder.AddProject<Projects.Taskify_Api>("api-service")
    .WithReference(postgresDb)
    .WithEnvironment("ConnectionPooling__Enabled", "true")
    .WithEnvironment("ConnectionPooling__MaxPoolSize", "100")
    .WithEnvironment("ConnectionPooling__MinPoolSize", "5")
    .WithEnvironment("ConnectionPooling__ConnectionIdleLifetime", "300");

// Add Blazor frontend
var blazorApp = builder.AddProject<Projects.Taskify_Blazor>("blazor-app")
    .WithReference(apiService);

builder.Build().Run();
```

### Advanced PostgreSQL Configuration with Health Checks
```csharp
// Program.cs with advanced configuration
var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL server with resource limits
var postgres = builder.AddPostgres("taskify-postgres")
    .WithImage("postgres:16-alpine")
    .WithImageTag("16-alpine")
    .WithEnvironment("POSTGRES_SHARED_PRELOAD_LIBRARIES", "pg_stat_statements")
    .WithEnvironment("POSTGRES_MAX_CONNECTIONS", "200")
    .WithEnvironment("POSTGRES_SHARED_BUFFERS", "256MB")
    .WithEnvironment("POSTGRES_EFFECTIVE_CACHE_SIZE", "1GB")
    .WithVolumeMount("postgres-data", "/var/lib/postgresql/data")
    .WithBindMount("./postgresql.conf", "/etc/postgresql/postgresql.conf")
    .WithHealthCheck()
    .WithEndpoint(containerPort: 5432, targetPort: 5432, name: "postgres");

// Database with connection pooling
var postgresDb = postgres.AddDatabase("taskify-db", "taskifydb")
    .WithEnvironment("Npgsql__ConnectionString__MaxPoolSize", "100")
    .WithEnvironment("Npgsql__ConnectionString__MinPoolSize", "5")
    .WithEnvironment("Npgsql__ConnectionString__ConnectionIdleLifetime", "300")
    .WithEnvironment("Npgsql__ConnectionString__ConnectionPruningInterval", "10")
    .WithEnvironment("Npgsql__ConnectionString__Timeout", "30")
    .WithEnvironment("Npgsql__ConnectionString__CommandTimeout", "60");

// API service with enhanced PostgreSQL integration
var apiService = builder.AddProject<Projects.Taskify_Api>("api-service")
    .WithReference(postgresDb)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("Logging__LogLevel__Npgsql", "Information")
    .WithEnvironment("Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command", "Information")
    .WithHealthCheck("database", "/health/database")
    .WithHealthCheck("ready", "/health/ready");

// Monitoring service
var monitoring = builder.AddProject<Projects.Taskify_Monitoring>("monitoring")
    .WithReference(postgres)
    .WithReference(apiService);

builder.Build().Run();
```

### Configuration with Retry Policies and Resilience
```csharp
// Program.cs with resilience configuration
var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL with retry configuration
var postgres = builder.AddPostgres("taskify-postgres")
    .WithHealthCheck()
    .WithEnvironment("PGOPTIONS", "-c statement_timeout=30000 -c idle_in_transaction_session_timeout=60000");

var postgresDb = postgres.AddDatabase("taskify-db")
    // Connection pool settings for collaborative applications
    .WithEnvironment("ConnectionStrings__taskify-db",
        "Host=taskify-postgres;Port=5432;Database=taskifydb;Username=postgres;Password={POSTGRES_PASSWORD};" +
        "Pooling=true;Maximum Pool Size=150;Minimum Pool Size=10;Connection Idle Lifetime=180;" +
        "Connection Pruning Interval=5;Connection Lifetime=1800;Timeout=45;Command Timeout=120;" +
        "SSL Mode=Prefer;Include Error Detail=true;Log Parameters=false;");

// API service with Polly retry policies
var apiService = builder.AddProject<Projects.Taskify_Api>("api-service")
    .WithReference(postgresDb)
    .WithEnvironment("Polly__Retry__MaxAttempts", "3")
    .WithEnvironment("Polly__Retry__InitialDelay", "00:00:01")
    .WithEnvironment("Polly__Retry__MaxDelay", "00:00:30")
    .WithEnvironment("Polly__CircuitBreaker__FailureThreshold", "5")
    .WithEnvironment("Polly__CircuitBreaker__DurationOfBreak", "00:01:00");

builder.Build().Run();
```

## 3. DbContext Configuration for Connection Pooling

### Basic DbContext Configuration
```csharp
// ApplicationDbContext.cs with connection pooling
using Microsoft.EntityFrameworkCore;
using Npgsql;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // DbSets...
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TaskItem> TaskItems => Set<TaskItem>();
    public DbSet<User> Users => Set<User>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var connectionString = "Host=localhost;Port=5432;Database=taskifydb;Username=postgres;Password=password;" +
                "Pooling=true;Maximum Pool Size=100;Minimum Pool Size=5;Connection Idle Lifetime=300;";

            optionsBuilder.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorCodesToAdd: null);
            });
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure entities...
    }
}
```

### Advanced DbContext with Custom Connection Pooling
```csharp
// ApplicationDbContext.cs with advanced pooling configuration
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

public class ApplicationDbContext : DbContext
{
    private readonly ILogger<ApplicationDbContext> _logger;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ILogger<ApplicationDbContext> logger) : base(options)
    {
        _logger = logger;
    }

    // Configure Npgsql data source with custom pooling
    public static void ConfigureNpgsql(IServiceCollection services, IConfiguration configuration)
    {
        var dataSourceBuilder = new NpgsqlDataSourceBuilder(configuration.GetConnectionString("DefaultConnection"));

        // Configure connection pooling
        dataSourceBuilder.ConnectionStringBuilder.MaxPoolSize = configuration.GetValue<int>("ConnectionPooling:MaxPoolSize", 100);
        dataSourceBuilder.ConnectionStringBuilder.MinPoolSize = configuration.GetValue<int>("ConnectionPooling:MinPoolSize", 5);
        dataSourceBuilder.ConnectionStringBuilder.ConnectionIdleLifetime = configuration.GetValue<int>("ConnectionPooling:ConnectionIdleLifetime", 300);
        dataSourceBuilder.ConnectionStringBuilder.ConnectionPruningInterval = configuration.GetValue<int>("ConnectionPooling:ConnectionPruningInterval", 10);
        dataSourceBuilder.ConnectionStringBuilder.ConnectionLifetime = configuration.GetValue<int>("ConnectionPooling:ConnectionLifetime", 3600);
        dataSourceBuilder.ConnectionStringBuilder.Timeout = configuration.GetValue<int>("ConnectionPooling:Timeout", 30);
        dataSourceBuilder.ConnectionStringBuilder.CommandTimeout = configuration.GetValue<int>("ConnectionPooling:CommandTimeout", 60);

        // Configure performance settings
        dataSourceBuilder.ConnectionStringBuilder.IncludeErrorDetail = configuration.GetValue<bool>("ConnectionPooling:IncludeErrorDetail", true);
        dataSourceBuilder.ConnectionStringBuilder.LogParameters = configuration.GetValue<bool>("ConnectionPooling:LogParameters", false);

        // Configure SSL based on environment
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        if (environment == "Development")
        {
            dataSourceBuilder.ConnectionStringBuilder.SslMode = SslMode.Disable;
            dataSourceBuilder.ConnectionStringBuilder.TrustServerCertificate = true;
        }
        else
        {
            dataSourceBuilder.ConnectionStringBuilder.SslMode = SslMode.Require;
            dataSourceBuilder.ConnectionStringBuilder.TrustServerCertificate = false;
        }

        var dataSource = dataSourceBuilder.Build();

        services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseNpgsql(dataSource, npgsqlOptions =>
            {
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: configuration.GetValue<int>("RetryPolicy:MaxRetryCount", 3),
                    maxRetryDelay: TimeSpan.FromSeconds(configuration.GetValue<int>("RetryPolicy:MaxRetryDelaySeconds", 30)),
                    errorCodesToAdd: null);

                // Configure command behavior
                npgsqlOptions.CommandTimeout(configuration.GetValue<int>("RetryPolicy:CommandTimeoutSeconds", 60));
                npgsqlOptions.EnableSensitiveDataLogging(configuration.GetValue<bool>("Logging:EnableSensitiveDataLogging", false));
                npgsqlOptions.EnableServiceProviderValidation();
                npgsqlOptions.EnableDetailedErrors(configuration.GetValue<bool>("Logging:EnableDetailedErrors", false));
            });

            // Configure performance monitoring
            if (configuration.GetValue<bool>("Monitoring:EnableQueryLogging", false))
            {
                options.LogTo(
                    filter: (eventId, level) => eventId.Id == CoreEventId.CommandExecuted,
                    logger: (eventId, level) => _logger?.Log(level, $"Database Query: {eventId}"));
            }
        });
    }

    // Configure connection pool monitoring
    public async Task<ConnectionPoolStatistics> GetConnectionPoolStatisticsAsync()
    {
        try
        {
            var connection = Database.GetDbConnection() as NpgsqlConnection;
            if (connection != null)
            {
                var stats = await connection.GetStatisticsAsync();
                return new ConnectionPoolStatistics
                {
                    Total = stats.Total,
                    Idle = stats.Idle,
                    Busy = stats.Busy,
                    Waiting = stats.Waiting,
                    Timestamp = DateTime.UtcNow
                };
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to get connection pool statistics");
        }

        return new ConnectionPoolStatistics();
    }
}

// DTO for connection pool statistics
public class ConnectionPoolStatistics
{
    public int Total { get; set; }
    public int Idle { get; set; }
    public int Busy { get; set; }
    public int Waiting { get; set; }
    public DateTime Timestamp { get; set; }
}
```

### Service Registration in Program.cs
```csharp
// Program.cs for API service with DbContext configuration
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Add Aspire service defaults
builder.AddServiceDefaults();

// Configure Npgsql with connection pooling
var connectionString = builder.Configuration.GetConnectionString("taskify-db") ??
    throw new InvalidOperationException("Connection string 'taskify-db' not found.");

// Build data source with custom pooling
var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);

// Configure connection pool settings
dataSourceBuilder.ConnectionStringBuilder.MaxPoolSize = builder.Configuration.GetValue<int>("ConnectionPooling:MaxPoolSize", 100);
dataSourceBuilder.ConnectionStringBuilder.MinPoolSize = builder.Configuration.GetValue<int>("ConnectionPooling:MinPoolSize", 5);
dataSourceBuilder.ConnectionStringBuilder.ConnectionIdleLifetime = builder.Configuration.GetValue<int>("ConnectionPooling:ConnectionIdleLifetime", 300);
dataSourceBuilder.ConnectionStringBuilder.ConnectionPruningInterval = builder.Configuration.GetValue<int>("ConnectionPooling:ConnectionPruningInterval", 10);
dataSourceBuilder.ConnectionStringBuilder.ConnectionLifetime = builder.Configuration.GetValue<int>("ConnectionPooling:ConnectionLifetime", 3600);
dataSourceBuilder.ConnectionStringBuilder.Timeout = builder.Configuration.GetValue<int>("ConnectionPooling:Timeout", 30);
dataSourceBuilder.ConnectionStringBuilder.CommandTimeout = builder.Configuration.GetValue<int>("ConnectionPooling:CommandTimeout", 60);

// Configure SSL based on environment
if (builder.Environment.IsDevelopment())
{
    dataSourceBuilder.ConnectionStringBuilder.SslMode = SslMode.Disable;
    dataSourceBuilder.ConnectionStringBuilder.TrustServerCertificate = true;
}
else
{
    dataSourceBuilder.ConnectionStringBuilder.SslMode = SslMode.Require;
    dataSourceBuilder.ConnectionStringBuilder.TrustServerCertificate = false;
}

var dataSource = dataSourceBuilder.Build();

// Add DbContext with enhanced configuration
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseNpgsql(dataSource, npgsqlOptions =>
    {
        npgsqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorCodesToAdd: null);

        npgsqlOptions.CommandTimeout(60);
        npgsqlOptions.EnableServiceProviderValidation();

        if (builder.Environment.IsDevelopment())
        {
            npgsqlOptions.EnableSensitiveDataLogging(true);
            npgsqlOptions.EnableDetailedErrors(true);
        }
    });

    // Configure query splitting for performance
    options.ConfigureWarnings(warnings => warnings.Throw(RelationalEventId.MultipleCollectionIncludeWarning));
});

// Add health checks for database
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>()
    .AddCheck<NpgsqlConnectionPoolHealthCheck>("npgsql-connection-pool");

// Register connection pool monitoring service
builder.Services.AddSingleton<IConnectionPoolMonitor, NpgsqlConnectionPoolMonitor>();

var app = builder.Build();

// Configure middleware
app.MapDefaultEndpoints();
app.UseHttpsRedirection();

// Map endpoints
app.MapGet("/health/database", async (ApplicationDbContext context) =>
{
    try
    {
        await context.Database.CanConnectAsync();
        return Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
    }
    catch (Exception ex)
    {
        return Results.Problem(detail: ex.Message, statusCode: 503);
    }
});

app.MapGet("/monitoring/connection-pool", async (IConnectionPoolMonitor monitor) =>
{
    var stats = await monitor.GetStatisticsAsync();
    return Results.Ok(stats);
});

app.Run();
```

## 4. Connection Pool Monitoring and Tuning

### Connection Pool Monitor Service
```csharp
// IConnectionPoolMonitor.cs
public interface IConnectionPoolMonitor
{
    Task<ConnectionPoolStatistics> GetStatisticsAsync();
    Task<IEnumerable<ConnectionPoolStatistics>> GetHistoricalStatisticsAsync(TimeSpan period);
    Task<bool> IsHealthyAsync();
    Task<ConnectionPoolRecommendations> GetRecommendationsAsync();
}

// NpgsqlConnectionPoolMonitor.cs
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Npgsql;

public class NpgsqlConnectionPoolMonitor : IConnectionPoolMonitor, IHealthCheck
{
    private readonly ILogger<NpgsqlConnectionPoolMonitor> _logger;
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly List<ConnectionPoolStatistics> _historicalStats;

    public NpgsqlConnectionPoolMonitor(
        ILogger<NpgsqlConnectionPoolMonitor> logger,
        ApplicationDbContext context,
        IMemoryCache cache)
    {
        _logger = logger;
        _context = context;
        _cache = cache;
        _historicalStats = new List<ConnectionPoolStatistics>();
    }

    public async Task<ConnectionPoolStatistics> GetStatisticsAsync()
    {
        try
        {
            var connection = _context.Database.GetDbConnection() as NpgsqlConnection;
            if (connection != null)
            {
                var stats = await connection.GetStatisticsAsync();
                var poolStats = new ConnectionPoolStatistics
                {
                    Total = stats.Total,
                    Idle = stats.Idle,
                    Busy = stats.Busy,
                    Waiting = stats.Waiting,
                    Timestamp = DateTime.UtcNow
                };

                // Store in cache and history
                _cache.Set("last-pool-stats", poolStats, TimeSpan.FromMinutes(1));
                _historicalStats.Add(poolStats);

                // Keep only last 24 hours of data
                var cutoff = DateTime.UtcNow.AddHours(-24);
                _historicalStats.RemoveAll(s => s.Timestamp < cutoff);

                return poolStats;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get connection pool statistics");
        }

        return new ConnectionPoolStatistics();
    }

    public async Task<IEnumerable<ConnectionPoolStatistics>> GetHistoricalStatisticsAsync(TimeSpan period)
    {
        var cutoff = DateTime.UtcNow.Subtract(period);
        return _historicalStats.Where(s => s.Timestamp >= cutoff).ToList();
    }

    public async Task<bool> IsHealthyAsync()
    {
        try
        {
            var stats = await GetStatisticsAsync();

            // Check for common issues
            if (stats.Waiting > 10)
            {
                _logger.LogWarning("Connection pool has {Waiting} waiting connections", stats.Waiting);
                return false;
            }

            if (stats.Busy >= stats.Total * 0.9)
            {
                _logger.LogWarning("Connection pool is {BusyPercent}% utilized",
                    (int)(stats.Busy / (double)stats.Total * 100));
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check connection pool health");
            return false;
        }
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var isHealthy = await IsHealthyAsync();
        var stats = await GetStatisticsAsync();

        var data = new Dictionary<string, object>
        {
            ["total"] = stats.Total,
            ["idle"] = stats.Idle,
            ["busy"] = stats.Busy,
            ["waiting"] = stats.Waiting,
            ["timestamp"] = stats.Timestamp
        };

        if (isHealthy)
        {
            return HealthCheckResult.Healthy("Connection pool is operating normally", data);
        }
        else
        {
            return HealthCheckResult.Unhealthy("Connection pool shows signs of stress", data);
        }
    }

    public async Task<ConnectionPoolRecommendations> GetRecommendationsAsync()
    {
        var stats = await GetStatisticsAsync();
        var historical = await GetHistoricalStatisticsAsync(TimeSpan.FromHours(1));

        var recommendations = new ConnectionPoolRecommendations();

        // Analyze pool utilization
        var avgBusy = historical.Any() ? historical.Average(s => s.Busy) : 0;
        var maxBusy = historical.Any() ? historical.Max(s => s.Busy) : 0;
        var avgWaiting = historical.Any() ? historical.Average(s => s.Waiting) : 0;

        // Recommend pool size adjustments
        if (maxBusy >= stats.Total * 0.9)
        {
            recommendations.MaxPoolSizeIncrease = $"Increase MaxPoolSize from {stats.Total} to {stats.Total * 2}";
            recommendations.Priority = "High";
        }

        if (avgWaiting > 5)
        {
            recommendations.MinPoolSizeIncrease = $"Increase MinPoolSize to reduce waiting connections";
            recommendations.Priority = "Medium";
        }

        // Recommend timeout adjustments
        if (stats.Waiting > 10)
        {
            recommendations.TimeoutIncrease = $"Increase connection timeout to handle high load periods";
            recommendations.Priority = "High";
        }

        // Recommend idle lifetime adjustments
        var avgIdle = historical.Any() ? historical.Average(s => s.Idle) : 0;
        if (avgIdle > stats.Total * 0.5)
        {
            recommendations.IdleLifetimeDecrease = $"Decrease ConnectionIdleLifetime to reduce resource usage";
            recommendations.Priority = "Low";
        }

        return recommendations;
    }
}

// DTOs for monitoring
public class ConnectionPoolRecommendations
{
    public string Priority { get; set; } = "Low";
    public string? MaxPoolSizeIncrease { get; set; }
    public string? MinPoolSizeIncrease { get; set; }
    public string? TimeoutIncrease { get; set; }
    public string? IdleLifetimeDecrease { get; set; }
}
```

### Monitoring Controller
```csharp
// ConnectionPoolController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ConnectionPoolController : ControllerBase
{
    private readonly IConnectionPoolMonitor _monitor;
    private readonly ILogger<ConnectionPoolController> _logger;

    public ConnectionPoolController(
        IConnectionPoolMonitor monitor,
        ILogger<ConnectionPoolController> logger)
    {
        _monitor = monitor;
        _logger = logger;
    }

    [HttpGet("statistics")]
    public async Task<ActionResult<ConnectionPoolStatistics>> GetStatistics()
    {
        var stats = await _monitor.GetStatisticsAsync();
        return Ok(stats);
    }

    [HttpGet("health")]
    public async Task<ActionResult<object>> GetHealth()
    {
        var isHealthy = await _monitor.IsHealthyAsync();
        var stats = await _monitor.GetStatisticsAsync();

        return Ok(new
        {
            IsHealthy = isHealthy,
            Statistics = stats,
            Timestamp = DateTime.UtcNow
        });
    }

    [HttpGet("recommendations")]
    public async Task<ActionResult<ConnectionPoolRecommendations>> GetRecommendations()
    {
        var recommendations = await _monitor.GetRecommendationsAsync();
        return Ok(recommendations);
    }

    [HttpGet("historical")]
    public async Task<ActionResult<IEnumerable<ConnectionPoolStatistics>>> GetHistorical(
        [FromQuery] int hours = 24)
    {
        var period = TimeSpan.FromHours(hours);
        var stats = await _monitor.GetHistoricalStatisticsAsync(period);
        return Ok(stats);
    }
}
```

## 5. Configuration Files

### appsettings.json (Development)
```json
{
  "ConnectionStrings": {
    "taskify-db": "Host=localhost;Port=5432;Database=taskifydb_dev;Username=postgres;Password=devpassword"
  },
  "ConnectionPooling": {
    "MaxPoolSize": 50,
    "MinPoolSize": 3,
    "ConnectionIdleLifetime": 180,
    "ConnectionPruningInterval": 10,
    "ConnectionLifetime": 1800,
    "Timeout": 20,
    "CommandTimeout": 45,
    "IncludeErrorDetail": true,
    "LogParameters": false
  },
  "RetryPolicy": {
    "MaxRetryCount": 3,
    "MaxRetryDelaySeconds": 15,
    "CommandTimeoutSeconds": 45
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Npgsql": "Information",
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    },
    "EnableSensitiveDataLogging": true,
    "EnableDetailedErrors": true
  },
  "Monitoring": {
    "EnableQueryLogging": true,
    "ConnectionPoolCheckInterval": 30
  }
}
```

### appsettings.json (Production)
```json
{
  "ConnectionStrings": {
    "taskify-db": "Host=prod-postgres.example.com;Port=5432;Database=taskifydb;Username=taskify_user;Password=${DB_PASSWORD}"
  },
  "ConnectionPooling": {
    "MaxPoolSize": 200,
    "MinPoolSize": 15,
    "ConnectionIdleLifetime": 600,
    "ConnectionPruningInterval": 5,
    "ConnectionLifetime": 7200,
    "Timeout": 30,
    "CommandTimeout": 120,
    "IncludeErrorDetail": false,
    "LogParameters": false
  },
  "RetryPolicy": {
    "MaxRetryCount": 5,
    "MaxRetryDelaySeconds": 60,
    "CommandTimeoutSeconds": 120
  },
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "Microsoft.AspNetCore": "Warning",
      "Npgsql": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Warning"
    },
    "EnableSensitiveDataLogging": false,
    "EnableDetailedErrors": false
  },
  "Monitoring": {
    "EnableQueryLogging": false,
    "ConnectionPoolCheckInterval": 60
  }
}
```

## 6. Performance Tuning Guidelines

### Collaborative Application Settings
```csharp
// Optimal settings for collaborative applications
public class CollaborativeApplicationPoolSettings
{
    // High concurrency settings
    public const int MaxPoolSize = 200;           // Support many simultaneous users
    public const int MinPoolSize = 20;            // Keep baseline connections ready
    public const int ConnectionIdleLifetime = 300; // 5 minutes before closing idle
    public const int ConnectionPruningInterval = 5; // Check frequently for cleanup

    // Timeout settings for responsiveness
    public const int ConnectionTimeout = 30;      // Fast connection establishment
    public const int CommandTimeout = 60;         // Allow longer operations

    // Lifetime management for load balancing
    public const int ConnectionLifetime = 1800;   // 30 minutes max connection lifetime
}

// Batch processing settings
public class BatchProcessingPoolSettings
{
    // Optimized for throughput
    public const int MaxPoolSize = 50;            // Fewer, longer-running connections
    public const int MinPoolSize = 5;             // Small baseline
    public const int ConnectionIdleLifetime = 900; // 15 minutes before cleanup
    public const int ConnectionPruningInterval = 15; // Less frequent cleanup

    // Longer timeouts for batch operations
    public const int ConnectionTimeout = 60;      // More time for complex queries
    public const int CommandTimeout = 300;        // 5 minutes for batch processing

    // Stable connections for reliability
    public const int ConnectionLifetime = 3600;   // 1 hour max connection lifetime
}
```

### Environment-Specific Tuning
```csharp
// Program.cs with environment-specific tuning
builder.Services.Configure<ConnectionPoolSettings>(builder.Configuration.GetSection("ConnectionPooling"));

// Environment-based configuration
var environment = builder.Environment;
var poolSettings = environment switch
{
    "Development" => new ConnectionPoolSettings
    {
        MaxPoolSize = 20,
        MinPoolSize = 2,
        ConnectionIdleLifetime = 120,
        Timeout = 15,
        CommandTimeout = 30
    },
    "Testing" => new ConnectionPoolSettings
    {
        MaxPoolSize = 10,
        MinPoolSize = 1,
        ConnectionIdleLifetime = 60,
        Timeout = 10,
        CommandTimeout = 30
    },
    "Production" => new ConnectionPoolSettings
    {
        MaxPoolSize = 200,
        MinPoolSize = 15,
        ConnectionIdleLifetime = 600,
        Timeout = 30,
        CommandTimeout = 120
    },
    _ => new ConnectionPoolSettings()
};
```

## 7. Best Practices and Common Issues

### Connection Pool Best Practices
```csharp
// DO: Configure appropriate pool sizes
dataSourceBuilder.ConnectionStringBuilder.MaxPoolSize = CalculateOptimalPoolSize();

// DO: Use environment-specific settings
if (builder.Environment.IsDevelopment())
{
    dataSourceBuilder.ConnectionStringBuilder.SslMode = SslMode.Disable;
}

// DO: Enable retry policies for resilience
options.UseNpgsql(dataSource, npgsqlOptions =>
{
    npgsqlOptions.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(30));
});

// DO: Monitor pool health
builder.Services.AddHealthChecks()
    .AddCheck<NpgsqlConnectionPoolHealthCheck>("npgsql-pool");

// DON'T: Set MaxPoolSize too low
// dataSourceBuilder.ConnectionStringBuilder.MaxPoolSize = 5; // Too low for most apps

// DON'T: Disable pooling in production
// dataSourceBuilder.ConnectionStringBuilder.Pooling = false; // Performance killer

// DON'T: Use extremely long connection lifetimes
// dataSourceBuilder.ConnectionStringBuilder.ConnectionLifetime = 86400; // 24 hours is too long

// DON'T: Ignore SSL in production
// dataSourceBuilder.ConnectionStringBuilder.SslMode = SslMode.Disable; // Security risk
```

### Common Issues and Solutions
```csharp
// Issue 1: Connection pool exhaustion
// Solution: Increase MaxPoolSize and monitor pool usage
dataSourceBuilder.ConnectionStringBuilder.MaxPoolSize = 200;
builder.Services.AddSingleton<IConnectionPoolMonitor, NpgsqlConnectionPoolMonitor>();

// Issue 2: Too many idle connections
// Solution: Decrease ConnectionIdleLifetime
dataSourceBuilder.ConnectionStringBuilder.ConnectionIdleLifetime = 180; // 3 minutes

// Issue 3: Slow connection establishment
// Solution: Increase MinPoolSize and decrease timeouts
dataSourceBuilder.ConnectionStringBuilder.MinPoolSize = 10;
dataSourceBuilder.ConnectionStringBuilder.Timeout = 30;

// Issue 4: Load balancing issues
// Solution: Set reasonable ConnectionLifetime
dataSourceBuilder.ConnectionStringBuilder.ConnectionLifetime = 1800; // 30 minutes

// Issue 5: Memory leaks from unclosed connections
// Solution: Use using statements and proper disposal
await using var connection = context.Database.GetDbConnection();
await connection.OpenAsync();
```

This comprehensive guide provides the exact configuration patterns for optimal Npgsql connection pooling when PostgreSQL is orchestrated through .NET Aspire, including specific connection string parameters, AppHost configuration, DbContext options, and monitoring strategies for collaborative applications.