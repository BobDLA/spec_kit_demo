using Aspire.Hosting.Lifecycle;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace Taskify.Aspire.Postgres.Examples;

/// <summary>
/// Complete implementation of Npgsql connection pooling with .NET Aspire
/// This demonstrates the exact configuration for optimal performance in collaborative applications
/// </summary>

#region AppHost Configuration

public class Program
{
    public static void Main(string[] args)
    {
        var builder = DistributedApplication.CreateBuilder(args);

        // Add PostgreSQL server with custom configuration
        var postgres = builder.AddPostgres("taskify-postgres")
            .WithEnvironment("POSTGRES_DB", "taskifydb")
            .WithEnvironment("POSTGRES_USER", "taskify_user")
            .WithEnvironment("POSTGRES_SHARED_PRELOAD_LIBRARIES", "pg_stat_statements")
            .WithEnvironment("POSTGRES_MAX_CONNECTIONS", "200")
            .WithEnvironment("POSTGRES_SHARED_BUFFERS", "256MB")
            .WithEnvironment("POSTGRES_EFFECTIVE_CACHE_SIZE", "1GB")
            .WithImage("postgres:16-alpine")
            .WithHealthCheck()
            .WithEndpoint(containerPort: 5432, targetPort: 5432, name: "postgres");

        // Add database with optimized connection pooling
        var postgresDb = postgres.AddDatabase("taskify-db", "taskifydb")
            .WithEnvironment("ConnectionStrings__taskify-db",
                "Host=taskify-postgres;Port=5432;Database=taskifydb;Username=taskify_user;Password={POSTGRES_PASSWORD};" +
                "Pooling=true;Maximum Pool Size=150;Minimum Pool Size=10;Connection Idle Lifetime=300;" +
                "Connection Pruning Interval=5;Connection Lifetime=1800;Timeout=45;Command Timeout=120;" +
                "SSL Mode=Prefer;Include Error Detail=true;Log Parameters=false;");

        // Add API service with enhanced PostgreSQL integration
        var apiService = builder.AddProject<Projects.Taskify_Api>("api-service")
            .WithReference(postgresDb)
            .WithEnvironment("ConnectionPooling__Enabled", "true")
            .WithEnvironment("ConnectionPooling__MaxPoolSize", "150")
            .WithEnvironment("ConnectionPooling__MinPoolSize", "10")
            .WithEnvironment("ConnectionPooling__ConnectionIdleLifetime", "300")
            .WithEnvironment("ConnectionPooling__ConnectionPruningInterval", "5")
            .WithEnvironment("ConnectionPooling__ConnectionLifetime", "1800")
            .WithEnvironment("ConnectionPooling__Timeout", "45")
            .WithEnvironment("ConnectionPooling__CommandTimeout", "120")
            .WithEnvironment("Polly__Retry__MaxAttempts", "3")
            .WithEnvironment("Polly__Retry__InitialDelay", "00:00:01")
            .WithEnvironment("Polly__Retry__MaxDelay", "00:00:30")
            .WithEnvironment("Polly__CircuitBreaker__FailureThreshold", "5")
            .WithEnvironment("Polly__CircuitBreaker__DurationOfBreak", "00:01:00")
            .WithHealthCheck("database", "/health/database")
            .WithHealthCheck("ready", "/health/ready");

        // Add Blazor frontend
        var blazorApp = builder.AddProject<Projects.Taskify_Blazor>("blazor-app")
            .WithReference(apiService)
            .WithEnvironment("ApiService__Url", "https://+api-service");

        // Add monitoring service
        var monitoring = builder.AddProject<Projects.Taskify_Monitoring>("monitoring")
            .WithReference(postgres)
            .WithReference(apiService);

        // Configure service discovery lifecycle
        builder.Services.AddLifecycleHook<AspireServiceLifecycleHook>();

        builder.Build().Run();
    }
}

public class AspireServiceLifecycleHook : IDistributedApplicationLifecycleHook
{
    public async Task BeforeStartAsync(DistributedApplicationModel appModel, CancellationToken cancellationToken = default)
    {
        // Configure additional service discovery or health checks here
        Console.WriteLine("🚀 Starting Aspire PostgreSQL with optimized connection pooling...");
        await Task.CompletedTask;
    }

    public async Task AfterEndpointsAllocatedAsync(DistributedApplicationModel appModel, CancellationToken cancellationToken = default)
    {
        Console.WriteLine("✅ PostgreSQL endpoints allocated and connection pooling configured");
        await Task.CompletedTask;
    }
}

#endregion

#region API Service Program.cs Configuration

public class ApiServiceProgram
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add Aspire service defaults
        builder.AddServiceDefaults();

        // Configure connection pooling settings
        builder.Services.Configure<ConnectionPoolSettings>(builder.Configuration.GetSection("ConnectionPooling"));

        // Configure Npgsql data source with connection pooling
        var connectionString = builder.Configuration.GetConnectionString("taskify-db") ??
            throw new InvalidOperationException("Connection string 'taskify-db' not found.");

        var dataSource = BuildOptimizedDataSource(connectionString, builder.Configuration, builder.Environment);

        // Add DbContext with enhanced configuration
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseNpgsql(dataSource, npgsqlOptions =>
            {
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: builder.Configuration.GetValue<int>("RetryPolicy:MaxRetryCount", 3),
                    maxRetryDelay: TimeSpan.FromSeconds(builder.Configuration.GetValue<int>("RetryPolicy:MaxRetryDelaySeconds", 30)),
                    errorCodesToAdd: null);

                npgsqlOptions.CommandTimeout(builder.Configuration.GetValue<int>("ConnectionPooling:CommandTimeout", 120));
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

        // Add health checks
        builder.Services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>()
            .AddCheck<NpgsqlConnectionPoolHealthCheck>("npgsql-connection-pool")
            .AddCheck<ConnectionPoolPerformanceHealthCheck>("npgsql-performance");

        // Register monitoring services
        builder.Services.AddSingleton<IConnectionPoolMonitor, NpgsqlConnectionPoolMonitor>();
        builder.Services.AddSingleton<ConnectionPoolMetricsCollector>();

        // Add controllers
        builder.Services.AddControllers();

        // Add authentication
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // JWT configuration
            });

        builder.Services.AddAuthorization();

        var app = builder.Build();

        // Configure middleware
        app.MapDefaultEndpoints();
        app.UseHttpsRedirection();
        app.UseAuthentication();
        app.UseAuthorization();

        // Health check endpoints
        app.MapGet("/health/database", async (ApplicationDbContext context) =>
        {
            try
            {
                await context.Database.CanConnectAsync();
                var stats = await context.GetConnectionPoolStatisticsAsync();
                return Results.Ok(new {
                    status = "healthy",
                    timestamp = DateTime.UtcNow,
                    connectionPool = stats
                });
            }
            catch (Exception ex)
            {
                return Results.Problem(detail: ex.Message, statusCode: 503);
            }
        });

        app.MapGet("/health/pool", async (IConnectionPoolMonitor monitor) =>
        {
            var stats = await monitor.GetStatisticsAsync();
            return Results.Ok(stats);
        });

        // Map controllers
        app.MapControllers();

        app.Run();
    }

    private static NpgsqlDataSource BuildOptimizedDataSource(
        string connectionString,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);

        // Configure connection pool settings from configuration
        dataSourceBuilder.ConnectionStringBuilder.MaxPoolSize = configuration.GetValue<int>("ConnectionPooling:MaxPoolSize", 150);
        dataSourceBuilder.ConnectionStringBuilder.MinPoolSize = configuration.GetValue<int>("ConnectionPooling:MinPoolSize", 10);
        dataSourceBuilder.ConnectionStringBuilder.ConnectionIdleLifetime = configuration.GetValue<int>("ConnectionPooling:ConnectionIdleLifetime", 300);
        dataSourceBuilder.ConnectionStringBuilder.ConnectionPruningInterval = configuration.GetValue<int>("ConnectionPooling:ConnectionPruningInterval", 5);
        dataSourceBuilder.ConnectionStringBuilder.ConnectionLifetime = configuration.GetValue<int>("ConnectionPooling:ConnectionLifetime", 1800);
        dataSourceBuilder.ConnectionStringBuilder.Timeout = configuration.GetValue<int>("ConnectionPooling:Timeout", 45);
        dataSourceBuilder.ConnectionStringBuilder.CommandTimeout = configuration.GetValue<int>("ConnectionPooling:CommandTimeout", 120);

        // Configure SSL based on environment
        if (environment.IsDevelopment())
        {
            dataSourceBuilder.ConnectionStringBuilder.SslMode = SslMode.Disable;
            dataSourceBuilder.ConnectionStringBuilder.TrustServerCertificate = true;
        }
        else
        {
            dataSourceBuilder.ConnectionStringBuilder.SslMode = SslMode.Require;
            dataSourceBuilder.ConnectionStringBuilder.TrustServerCertificate = false;
        }

        // Configure performance settings
        dataSourceBuilder.ConnectionStringBuilder.IncludeErrorDetail = configuration.GetValue<bool>("ConnectionPooling:IncludeErrorDetail", false);
        dataSourceBuilder.ConnectionStringBuilder.LogParameters = configuration.GetValue<bool>("ConnectionPooling:LogParameters", false);

        return dataSourceBuilder.Build();
    }
}

#endregion

#region DbContext with Enhanced Connection Pooling

public class ApplicationDbContext : DbContext
{
    private readonly ILogger<ApplicationDbContext> _logger;
    private readonly ConnectionPoolMetricsCollector _metricsCollector;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ILogger<ApplicationDbContext> logger,
        ConnectionPoolMetricsCollector metricsCollector = null) : base(options)
    {
        _logger = logger;
        _metricsCollector = metricsCollector;
    }

    // DbSets for the application
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TaskItem> TaskItems => Set<TaskItem>();
    public DbSet<User> Users => Set<User>();
    public DbSet<ProjectMembership> ProjectMemberships => Set<ProjectMembership>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure entities
        modelBuilder.Entity<Project>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(300);
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Priority).IsRequired().HasMaxLength(20);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Project)
                .WithMany(p => p.Tasks)
                .HasForeignKey(e => e.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.AssignedTo)
                .WithMany(u => u.AssignedTasks)
                .HasForeignKey(e => e.AssignedToId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(e => e.Email).IsUnique();
        });

        modelBuilder.Entity<ProjectMembership>(entity =>
        {
            entity.HasKey(e => new { e.ProjectId, e.UserId });

            entity.HasOne(e => e.Project)
                .WithMany(p => p.Members)
                .HasForeignKey(e => e.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.User)
                .WithMany(u => u.ProjectMemberships)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var result = await base.SaveChangesAsync(cancellationToken);

            // Record metrics
            _metricsCollector?.RecordSaveChanges(stopwatch.ElapsedMilliseconds, true);

            return result;
        }
        catch (Exception ex)
        {
            _metricsCollector?.RecordSaveChanges(stopwatch.ElapsedMilliseconds, false);
            _logger.LogError(ex, "Error saving changes to database");
            throw;
        }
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
            _logger.LogError(ex, "Failed to get connection pool statistics");
        }

        return new ConnectionPoolStatistics();
    }

    // Performance monitoring for queries
    public override async Task<int> ExecuteSqlRawAsync(string sql, params object[] parameters)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var result = await base.ExecuteSqlRawAsync(sql, parameters);

            _metricsCollector?.RecordQuery(stopwatch.ElapsedMilliseconds, true);

            return result;
        }
        catch (Exception ex)
        {
            _metricsCollector?.RecordQuery(stopwatch.ElapsedMilliseconds, false);
            _logger.LogError(ex, "Error executing SQL: {Sql}", sql);
            throw;
        }
    }
}

#endregion

#region Connection Pool Monitoring Services

public interface IConnectionPoolMonitor
{
    Task<ConnectionPoolStatistics> GetStatisticsAsync();
    Task<IEnumerable<ConnectionPoolStatistics>> GetHistoricalStatisticsAsync(TimeSpan period);
    Task<bool> IsHealthyAsync();
    Task<ConnectionPoolRecommendations> GetRecommendationsAsync();
}

public class NpgsqlConnectionPoolMonitor : IConnectionPoolMonitor, IHealthCheck
{
    private readonly ILogger<NpgsqlConnectionPoolMonitor> _logger;
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly ConcurrentQueue<ConnectionPoolStatistics> _historicalStats;
    private readonly Timer _cleanupTimer;

    public NpgsqlConnectionPoolMonitor(
        ILogger<NpgsqlConnectionPoolMonitor> logger,
        ApplicationDbContext context,
        IMemoryCache cache)
    {
        _logger = logger;
        _context = context;
        _cache = cache;
        _historicalStats = new ConcurrentQueue<ConnectionPoolStatistics>();

        // Cleanup old statistics every hour
        _cleanupTimer = new Timer(CleanupOldStatistics, null, TimeSpan.FromHours(1), TimeSpan.FromHours(1));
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
                _historicalStats.Enqueue(poolStats);

                // Keep only last 24 hours of data
                while (_historicalStats.Count > 1440) // 24 hours * 60 minutes
                {
                    _historicalStats.TryDequeue(out _);
                }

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
            recommendations.MaxPoolSizeIncrease = $"Increase MaxPoolSize from {stats.Total} to {Math.Min(stats.Total * 2, 500)}";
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

    private void CleanupOldStatistics(object state)
    {
        var cutoff = DateTime.UtcNow.AddHours(-24);
        var itemsToRemove = new List<ConnectionPoolStatistics>();

        foreach (var stat in _historicalStats)
        {
            if (stat.Timestamp < cutoff)
            {
                itemsToRemove.Add(stat);
            }
            else
            {
                break; // Queue is ordered by timestamp
            }
        }

        foreach (var item in itemsToRemove)
        {
            _historicalStats.TryDequeue(out _);
        }
    }

    public void Dispose()
    {
        _cleanupTimer?.Dispose();
    }
}

public class ConnectionPoolPerformanceHealthCheck : IHealthCheck
{
    private readonly IConnectionPoolMonitor _monitor;
    private readonly ILogger<ConnectionPoolPerformanceHealthCheck> _logger;

    public ConnectionPoolPerformanceHealthCheck(
        IConnectionPoolMonitor monitor,
        ILogger<ConnectionPoolPerformanceHealthCheck> logger)
    {
        _monitor = monitor;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var stats = await _monitor.GetStatisticsAsync();
            var recommendations = await _monitor.GetRecommendationsAsync();

            var data = new Dictionary<string, object>
            {
                ["total"] = stats.Total,
                ["idle"] = stats.Idle,
                ["busy"] = stats.Busy,
                ["waiting"] = stats.Waiting,
                ["utilization"] = stats.Total > 0 ? (double)stats.Busy / stats.Total : 0,
                ["recommendations"] = recommendations
            };

            // Determine health status based on performance metrics
            var utilization = stats.Total > 0 ? (double)stats.Busy / stats.Total : 0;

            if (stats.Waiting > 10 || utilization > 0.9)
            {
                return HealthCheckResult.Unhealthy("Connection pool under high stress", data);
            }
            else if (stats.Waiting > 5 || utilization > 0.7)
            {
                return HealthCheckResult.Degraded("Connection pool showing moderate stress", data);
            }
            else
            {
                return HealthCheckResult.Healthy("Connection pool performance is optimal", data);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check connection pool performance");
            return HealthCheckResult.Unhealthy("Failed to check connection pool performance");
        }
    }
}

#endregion

#region Metrics Collection

public class ConnectionPoolMetricsCollector
{
    private readonly ILogger<ConnectionPoolMetricsCollector> _logger;
    private readonly ConcurrentQueue<QueryMetric> _queryMetrics;
    private readonly ConcurrentQueue<SaveChangesMetric> _saveChangesMetrics;
    private readonly Timer _metricsReportingTimer;

    public ConnectionPoolMetricsCollector(ILogger<ConnectionPoolMetricsCollector> logger)
    {
        _logger = logger;
        _queryMetrics = new ConcurrentQueue<QueryMetric>();
        _saveChangesMetrics = new ConcurrentQueue<SaveChangesMetric>();

        // Report metrics every minute
        _metricsReportingTimer = new Timer(ReportMetrics, null, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));
    }

    public void RecordQuery(long durationMs, bool success)
    {
        _queryMetrics.Enqueue(new QueryMetric
        {
            DurationMs = durationMs,
            Success = success,
            Timestamp = DateTime.UtcNow
        });
    }

    public void RecordSaveChanges(long durationMs, bool success)
    {
        _saveChangesMetrics.Enqueue(new SaveChangesMetric
        {
            DurationMs = durationMs,
            Success = success,
            Timestamp = DateTime.UtcNow
        });
    }

    private void ReportMetrics(object state)
    {
        try
        {
            var queryMetrics = new List<QueryMetric>();
            while (_queryMetrics.TryDequeue(out var queryMetric) && queryMetrics.Count < 1000)
            {
                queryMetrics.Add(queryMetric);
            }

            var saveChangesMetrics = new List<SaveChangesMetric>();
            while (_saveChangesMetrics.TryDequeue(out var saveChangesMetric) && saveChangesMetrics.Count < 1000)
            {
                saveChangesMetrics.Add(saveChangesMetric);
            }

            if (queryMetrics.Any())
            {
                var avgQueryDuration = queryMetrics.Average(m => m.DurationMs);
                var successRate = (double)queryMetrics.Count(m => m.Success) / queryMetrics.Count * 100;

                _logger.LogInformation(
                    "Query Performance - Avg Duration: {AvgDuration}ms, Success Rate: {SuccessRate:F1}%, Total Queries: {TotalQueries}",
                    avgQueryDuration, successRate, queryMetrics.Count);
            }

            if (saveChangesMetrics.Any())
            {
                var avgSaveDuration = saveChangesMetrics.Average(m => m.DurationMs);
                var successRate = (double)saveChangesMetrics.Count(m => m.Success) / saveChangesMetrics.Count * 100;

                _logger.LogInformation(
                    "SaveChanges Performance - Avg Duration: {AvgDuration}ms, Success Rate: {SuccessRate:F1}%, Total Operations: {TotalOperations}",
                    avgSaveDuration, successRate, saveChangesMetrics.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to report connection pool metrics");
        }
    }

    public void Dispose()
    {
        _metricsReportingTimer?.Dispose();
    }
}

public class QueryMetric
{
    public long DurationMs { get; set; }
    public bool Success { get; set; }
    public DateTime Timestamp { get; set; }
}

public class SaveChangesMetric
{
    public long DurationMs { get; set; }
    public bool Success { get; set; }
    public DateTime Timestamp { get; set; }
}

#endregion

#region DTOs and Configuration Models

public class ConnectionPoolStatistics
{
    public int Total { get; set; }
    public int Idle { get; set; }
    public int Busy { get; set; }
    public int Waiting { get; set; }
    public DateTime Timestamp { get; set; }
}

public class ConnectionPoolRecommendations
{
    public string Priority { get; set; } = "Low";
    public string? MaxPoolSizeIncrease { get; set; }
    public string? MinPoolSizeIncrease { get; set; }
    public string? TimeoutIncrease { get; set; }
    public string? IdleLifetimeDecrease { get; set; }
}

public class ConnectionPoolSettings
{
    public int MaxPoolSize { get; set; } = 150;
    public int MinPoolSize { get; set; } = 10;
    public int ConnectionIdleLifetime { get; set; } = 300;
    public int ConnectionPruningInterval { get; set; } = 5;
    public int ConnectionLifetime { get; set; } = 1800;
    public int Timeout { get; set; } = 45;
    public int CommandTimeout { get; set; } = 120;
    public bool IncludeErrorDetail { get; set; } = false;
    public bool LogParameters { get; set; } = false;
}

// Entity Models
public class Project
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
    public ICollection<ProjectMembership> Members { get; set; } = new List<ProjectMembership>();
}

public class TaskItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Todo";
    public string Priority { get; set; } = "Medium";
    public Guid ProjectId { get; set; }
    public Guid? AssignedToId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Project Project { get; set; } = null!;
    public User? AssignedTo { get; set; }
}

public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public ICollection<ProjectMembership> ProjectMemberships { get; set; } = new List<ProjectMembership>();
    public ICollection<TaskItem> AssignedTasks { get; set; } = new List<TaskItem>();
}

public class ProjectMembership
{
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "Member";
    public DateTime JoinedAt { get; set; }

    public Project Project { get; set; } = null!;
    public User User { get; set; } = null!;
}

#endregion

#region API Controllers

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

#endregion

/*
## Usage Instructions

### 1. Install Required NuGet Packages

```bash
# AppHost project
dotnet add package Aspire.Hosting.PostgreSQL
dotnet add package Aspire.Npgsql.EntityFrameworkCore.PostgreSQL

# API Service project
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add package Microsoft.Extensions.Diagnostics.HealthChecks
dotnet add package Microsoft.Extensions.Caching.Memory
```

### 2. Configure Connection Strings

In appsettings.json:
```json
{
  "ConnectionStrings": {
    "taskify-db": "Host=localhost;Port=5432;Database=taskifydb;Username=taskify_user;Password=yourpassword"
  },
  "ConnectionPooling": {
    "MaxPoolSize": 150,
    "MinPoolSize": 10,
    "ConnectionIdleLifetime": 300,
    "ConnectionPruningInterval": 5,
    "ConnectionLifetime": 1800,
    "Timeout": 45,
    "CommandTimeout": 120
  }
}
```

### 3. Run the Application

```bash
# Start the Aspire AppHost
dotnet run --project AppHost

# Or run individual services
dotnet run --project ApiService
dotnet run --project BlazorApp
```

### 4. Monitor Connection Pool

Access the monitoring endpoints:
- GET `/health/database` - Database and connection pool health
- GET `/api/connectionpool/statistics` - Current pool statistics
- GET `/api/connectionpool/recommendations` - Optimization recommendations
- GET `/api/connectionpool/historical?hours=24` - Historical statistics

### 5. Key Performance Indicators

Monitor these metrics:
- **Pool Utilization**: (Busy / Total) should be < 80%
- **Waiting Connections**: Should be < 5 consistently
- **Connection Lifetime**: Balances between load distribution and overhead
- **Idle Connections**: Should balance between readiness and resource usage

### 6. Environment-Specific Tuning

- **Development**: MaxPoolSize=20, MinPoolSize=2, shorter timeouts
- **Testing**: MaxPoolSize=10, MinPoolSize=1, very short timeouts
- **Production**: MaxPoolSize=150-200, MinPoolSize=10-15, longer timeouts

This complete implementation provides optimal Npgsql connection pooling configuration for .NET Aspire orchestrated PostgreSQL, with comprehensive monitoring and automatic tuning recommendations for collaborative applications.
*/