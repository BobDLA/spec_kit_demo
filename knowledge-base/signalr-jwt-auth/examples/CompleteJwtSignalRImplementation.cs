// Complete JWT SignalR Implementation Example
// This file contains all the essential code patterns for JWT authentication in SignalR with .NET Aspire

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

// ==========================================================
// 1. API SERVICE PROGRAM.CS CONFIGURATION
// ==========================================================

public class ApiServiceProgram
{
    public static void ConfigureApiService(WebApplicationBuilder builder)
    {
        // Add Aspire service defaults
        builder.AddServiceDefaults();

        // Configure JWT Authentication with SignalR support
        builder.Services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidAudience = builder.Configuration["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(builder.Configuration["Jwt:SecretKey"]!)),
                ClockSkew = TimeSpan.FromMinutes(5)
            };

            // Critical: Configure SignalR JWT handling
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"];
                    var path = context.HttpContext.Request.Path;

                    // SignalR sends JWT tokens via query string
                    if (!string.IsNullOrEmpty(accessToken) &&
                        path.StartsWithSegments("/hubs"))
                    {
                        context.Token = accessToken;
                    }

                    return Task.CompletedTask;
                },
                OnAuthenticationFailed = context =>
                {
                    if (context.Exception is SecurityTokenExpiredException)
                    {
                        context.Response.Headers.Add("Token-Expired", "true");
                    }
                    return Task.CompletedTask;
                }
            };
        });

        // Add Authorization policies for different access levels
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("RequireAuthenticatedUser", policy =>
                policy.RequireAuthenticatedUser());

            options.AddPolicy("RequireProjectMember", policy =>
                policy.RequireClaim("project_membership", "true")
                      .RequireAuthenticatedUser());

            options.AddPolicy("RequireManagerRole", policy =>
                policy.RequireRole("Manager", "Admin")
                      .RequireAuthenticatedUser());

            options.AddPolicy("RequireTaskAssignment", policy =>
                policy.RequireClaim("permission", "task:assign")
                      .RequireAuthenticatedUser());
        });

        // Add SignalR with security configuration
        builder.Services.AddSignalR(options =>
        {
            options.EnableDetailedErrors = builder.Environment.IsDevelopment();
            options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
            options.KeepAliveInterval = TimeSpan.FromSeconds(15);
            options.HandshakeTimeout = TimeSpan.FromSeconds(15);

            // Enable message size limits for security
            options.MaximumMessageSize = 32768; // 32KB
            options.StreamBufferCapacity = 10;
        });

        // Register services and hubs
        builder.Services.AddScoped<IKanbanHub, KanbanHub>();
        builder.Services.AddScoped<IProjectService, ProjectService>();
        builder.Services.AddScoped<ITaskService, TaskService>();
        builder.Services.AddScoped<IJwtService, JwtService>();

        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();
    }
}

// ==========================================================
// 2. BLAZOR SERVER PROGRAM.CS CONFIGURATION
// ==========================================================

public class BlazorAppProgram
{
    public static void ConfigureBlazorApp(WebApplicationBuilder builder)
    {
        // Add Aspire service defaults
        builder.AddServiceDefaults();

        builder.Services.AddRazorPages();
        builder.Services.AddServerSideBlazor();

        // Configure JWT authentication for Blazor Server
        builder.Services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidAudience = builder.Configuration["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(builder.Configuration["Jwt:SecretKey"]!)),
                ClockSkew = TimeSpan.FromMinutes(5)
            };
        });

        builder.Services.AddAuthorization();

        // Register SignalR hub service with JWT token management
        builder.Services.AddScoped(sp =>
        {
            var navigationManager = sp.GetRequiredService<NavigationManager>();
            var accessTokenProvider = sp.GetRequiredService<IAccessTokenProvider>();
            var logger = sp.GetRequiredService<ILogger<KanbanHubService>>();

            return new KanbanHubService(navigationManager, accessTokenProvider, logger);
        });

        // Register JWT token service
        builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
        builder.Services.AddScoped<IProjectService, ProjectService>();
    }
}

// ==========================================================
// 3. ASPRIRE APPHOST CONFIGURATION
// ==========================================================

public class AspireAppHostConfiguration
{
    public static void ConfigureAppHost(IDistributedApplicationBuilder builder)
    {
        // Add API service with SignalR
        var apiService = builder.AddProject<Projects.ApiService>("api-service")
            .WithEnvironment("Jwt__Issuer", "https://localhost:7001")
            .WithEnvironment("Jwt__Audience", "Taskify")
            .WithEnvironment("Jwt__SecretKey", builder.CreateStableSecret("jwt-secret-key"))
            .WithReference(builder.AddPostgres("taskify-db"))
            .WithReference(builder.AddRedis("taskify-cache"));

        // Add Blazor Server app with API reference
        var blazorApp = builder.AddProject<Projects.BlazorApp>("blazor-app")
            .WithReference(apiService)  // Service discovery for API
            .WithEnvironment("ApiService__Url", "https://+api-service")
            .WithEnvironment("Jwt__Issuer", "https://localhost:7001")
            .WithEnvironment("Jwt__Audience", "Taskify")
            .WithEnvironment("Jwt__SecretKey", builder.CreateStableSecret("jwt-secret-key"));
    }
}

// ==========================================================
// 4. SIGNALR HUB WITH JWT AUTHORIZATION
// ==========================================================

[Authorize]
public class KanbanHub : Hub, IKanbanHub
{
    private readonly ILogger<KanbanHub> _logger;
    private readonly ITaskService _taskService;
    private readonly IProjectService _projectService;

    public KanbanHub(
        ILogger<KanbanHub> logger,
        ITaskService taskService,
        IProjectService projectService)
    {
        _logger = logger;
        _taskService = taskService;
        _projectService = projectService;
    }

    // JWT Claims Extraction Methods
    private string GetCurrentUserId()
    {
        return Context.UserIdentifier ??
               Context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
               Context.User.FindFirst("sub")?.Value ??
               Context.User.FindFirst("user_id")?.Value ??
               throw new HubException("User ID not found in token");
    }

    private string GetCurrentUserName()
    {
        return Context.User.FindFirst(ClaimTypes.Name)?.Value ??
               Context.User.FindFirst("name")?.Value ??
               Context.User.FindFirst("preferred_username")?.Value ??
               "Unknown User";
    }

    private IEnumerable<string> GetUserProjects()
    {
        return Context.User.FindAll("project_membership")
                          .Select(c => c.Value);
    }

    private bool HasProjectAccess(string projectId)
    {
        return GetUserProjects().Contains(projectId);
    }

    private bool IsUserInRole(string role)
    {
        return Context.User.IsInRole(role);
    }

    private bool HasPermission(string permission)
    {
        return Context.User.HasClaim(c =>
            c.Type == "permission" && c.Value == permission);
    }

    // Hub Methods with Authorization

    public async Task JoinProjectAsync(string projectId)
    {
        var userId = GetCurrentUserId();
        var userName = GetCurrentUserName();

        // Verify user has access to the project
        if (!HasProjectAccess(projectId))
        {
            throw new HubException($"Access denied to project {projectId}");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, projectId);

        _logger.LogInformation("User {UserId} ({UserName}) joined project {ProjectId}",
            userId, userName, projectId);

        // Notify other users in the project
        await Clients.OthersInGroup(projectId)
            .SendAsync("UserJoinedProject", new UserJoinedProjectEvent
            {
                ProjectId = projectId,
                UserId = userId,
                UserName = userName,
                Timestamp = DateTime.UtcNow
            });
    }

    public async Task LeaveProjectAsync(string projectId)
    {
        var userId = GetCurrentUserId();
        var userName = GetCurrentUserName();

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, projectId);

        _logger.LogInformation("User {UserId} ({UserName}) left project {ProjectId}",
            userId, userName, projectId);

        // Notify other users in the project
        await Clients.OthersInGroup(projectId)
            .SendAsync("UserLeftProject", new UserLeftProjectEvent
            {
                ProjectId = projectId,
                UserId = userId,
                UserName = userName,
                Timestamp = DateTime.UtcNow
            });
    }

    [Authorize(Policy = "RequireProjectMember")]
    public async Task<TaskMoveResult> TaskMovedAsync(TaskMoveRequest request)
    {
        var userId = GetCurrentUserId();
        var userName = GetCurrentUserName();

        try
        {
            // Validate request
            if (!HasProjectAccess(request.ProjectId))
            {
                return new TaskMoveResult
                {
                    Success = false,
                    ErrorMessage = "Access denied to project"
                };
            }

            // Execute move
            request.UserId = userId;
            var result = await _taskService.MoveTaskAsync(request);

            if (result.Success)
            {
                // Broadcast to other users in the project
                await Clients.OthersInGroup(request.ProjectId)
                    .SendAsync("TaskMoved", new TaskMovedEvent
                    {
                        TaskId = request.TaskId,
                        ProjectId = request.ProjectId,
                        OldStatus = result.OldStatus,
                        NewStatus = request.NewStatus,
                        MovedByUserId = userId,
                        MovedByUserName = userName,
                        Timestamp = DateTime.UtcNow
                    });
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error moving task {TaskId} by user {UserId}",
                request.TaskId, userId);

            throw new HubException("Failed to move task. Please try again.");
        }
    }

    [Authorize(Policy = "RequireTaskAssignment")]
    public async Task<TaskUpdateResult> AssignTaskAsync(string taskId, string assignedUserId)
    {
        var currentUserId = GetCurrentUserId();

        try
        {
            var result = await _taskService.AssignTaskAsync(taskId, assignedUserId, currentUserId);

            if (result.Success)
            {
                // Broadcast to project members
                await Clients.Group(result.Task.ProjectId)
                    .SendAsync("TaskAssigned", new TaskAssignedEvent
                    {
                        TaskId = taskId,
                        AssignedUserId = assignedUserId,
                        AssignedByUserId = currentUserId,
                        Timestamp = DateTime.UtcNow
                    });
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning task {TaskId}", taskId);
            throw new HubException("Failed to assign task. Please try again.");
        }
    }

    [Authorize(Roles = "Manager,Admin")]
    public async Task<bool> DeleteTaskAsync(string taskId)
    {
        var userId = GetCurrentUserId();

        try
        {
            var result = await _taskService.DeleteTaskAsync(taskId, userId);

            if (result)
            {
                // Broadcast to project members
                await Clients.Group($"task_{taskId}")
                    .SendAsync("TaskDeleted", new TaskDeletedEvent
                    {
                        TaskId = taskId,
                        DeletedByUserId = userId,
                        Timestamp = DateTime.UtcNow
                    });
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting task {TaskId}", taskId);
            throw new HubException("Failed to delete task. Please try again.");
        }
    }

    public override async Task OnConnectedAsync()
    {
        var userId = GetCurrentUserId();
        var userName = GetCurrentUserName();

        _logger.LogInformation("User {UserId} ({UserName}) connected to SignalR hub with connection {ConnectionId}",
            userId, userName, Context.ConnectionId);

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = GetCurrentUserId();
        var userName = GetCurrentUserName();

        _logger.LogInformation("User {UserId} ({UserName}) disconnected from SignalR hub with connection {ConnectionId}",
            userId, userName, Context.ConnectionId);

        // Clean up user from all project groups
        // This would typically be handled by a cleanup service

        await base.OnDisconnectedAsync(exception);
    }
}

// ==========================================================
// 5. BLAZOR SERVER SIGNALR SERVICE WITH JWT
// ==========================================================

public class KanbanHubService : IKanbanHubService, IDisposable
{
    private readonly HubConnection _hubConnection;
    private readonly IAccessTokenProvider _accessTokenProvider;
    private readonly ILogger<KanbanHubService> _logger;
    private bool _disposed = false;

    public event Func<TaskMovedEvent, Task>? OnTaskMoved;
    public event Func<UserJoinedProjectEvent, Task>? OnUserJoined;
    public event Func<UserLeftProjectEvent, Task>? OnUserLeft;
    public event Func<TaskAssignedEvent, Task>? OnTaskAssigned;
    public event Func<TaskDeletedEvent, Task>? OnTaskDeleted;

    public KanbanHubService(
        NavigationManager navigationManager,
        IAccessTokenProvider accessTokenProvider,
        ILogger<KanbanHubService> logger)
    {
        _accessTokenProvider = accessTokenProvider;
        _logger = logger;

        var hubUrl = navigationManager.ToAbsoluteUri("/hubs/kanban");

        _hubConnection = new HubConnectionBuilder()
            .WithUrl(hubUrl, options =>
            {
                // Configure JWT token provider for SignalR
                options.AccessTokenProvider = async () =>
                {
                    try
                    {
                        var tokenResult = await _accessTokenProvider.RequestAccessToken();
                        if (tokenResult.TryGetToken(out var token))
                        {
                            return token.Value;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error accessing access token for SignalR");
                    }

                    return string.Empty;
                };

                // Configure transport options
                options.Transports = HttpTransportType.WebSockets | HttpTransportType.LongPolling;
                options.SkipNegotiation = false;
            })
            .WithAutomaticReconnect(new SignalRAutoReconnectOptions())
            .ConfigureLogging(logging => logging.SetMinimumLevel(LogLevel.Information))
            .Build();

        SetupEventHandlers();
    }

    public async Task ConnectAsync()
    {
        if (_hubConnection.State == HubConnectionState.Disconnected)
        {
            try
            {
                await _hubConnection.StartAsync();
                _logger.LogInformation("Connected to SignalR hub successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error connecting to SignalR hub");
                throw;
            }
        }
    }

    public async Task DisconnectAsync()
    {
        if (_hubConnection.State == HubConnectionState.Connected)
        {
            try
            {
                await _hubConnection.StopAsync();
                _logger.LogInformation("Disconnected from SignalR hub successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disconnecting from SignalR hub");
            }
        }
    }

    public async Task JoinProjectAsync(string projectId)
    {
        try
        {
            await _hubConnection.SendAsync("JoinProjectAsync", projectId);
            _logger.LogInformation("Joined project {ProjectId}", projectId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error joining project {ProjectId}", projectId);
            throw;
        }
    }

    public async Task LeaveProjectAsync(string projectId)
    {
        try
        {
            await _hubConnection.SendAsync("LeaveProjectAsync", projectId);
            _logger.LogInformation("Left project {ProjectId}", projectId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error leaving project {ProjectId}", projectId);
            throw;
        }
    }

    public async Task<TaskMoveResult> MoveTaskAsync(TaskMoveRequest request)
    {
        try
        {
            var result = await _hubConnection.InvokeAsync<TaskMoveResult>("TaskMovedAsync", request);
            _logger.LogInformation("Moved task {TaskId} to status {NewStatus}", request.TaskId, request.NewStatus);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error moving task {TaskId}", request.TaskId);
            throw;
        }
    }

    public async Task<TaskUpdateResult> AssignTaskAsync(string taskId, string assignedUserId)
    {
        try
        {
            var result = await _hubConnection.InvokeAsync<TaskUpdateResult>("AssignTaskAsync", taskId, assignedUserId);
            _logger.LogInformation("Assigned task {TaskId} to user {UserId}", taskId, assignedUserId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning task {TaskId}", taskId);
            throw;
        }
    }

    private void SetupEventHandlers()
    {
        _hubConnection.On<TaskMovedEvent>("TaskMoved", async (eventData) =>
        {
            if (OnTaskMoved != null)
            {
                await OnTaskMoved(eventData);
            }
        });

        _hubConnection.On<UserJoinedProjectEvent>("UserJoinedProject", async (eventData) =>
        {
            if (OnUserJoined != null)
            {
                await OnUserJoined(eventData);
            }
        });

        _hubConnection.On<UserLeftProjectEvent>("UserLeftProject", async (eventData) =>
        {
            if (OnUserLeft != null)
            {
                await OnUserLeft(eventData);
            }
        });

        _hubConnection.On<TaskAssignedEvent>("TaskAssigned", async (eventData) =>
        {
            if (OnTaskAssigned != null)
            {
                await OnTaskAssigned(eventData);
            }
        });

        _hubConnection.On<TaskDeletedEvent>("TaskDeleted", async (eventData) =>
        {
            if (OnTaskDeleted != null)
            {
                await OnTaskDeleted(eventData);
            }
        });

        // Connection lifecycle events
        _hubConnection.Reconnecting += async (exception) =>
        {
            _logger.LogWarning("SignalR hub reconnecting: {Error}", exception?.Message);
            await Task.CompletedTask;
        };

        _hubConnection.Reconnected += async (connectionId) =>
        {
            _logger.LogInformation("SignalR hub reconnected with connection ID: {ConnectionId}", connectionId);
            await Task.CompletedTask;
        };

        _hubConnection.Closed += async (exception) =>
        {
            _logger.LogWarning("SignalR hub closed: {Error}", exception?.Message);
            await Task.CompletedTask;
        };
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            try
            {
                _hubConnection?.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing hub connection");
            }
            _disposed = true;
        }
    }
}

// Custom automatic reconnect options
public class SignalRAutoReconnectOptions : IRetryPolicy
{
    private readonly TimeSpan[] _delays = {
        TimeSpan.FromSeconds(0),
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(10),
        TimeSpan.FromSeconds(30)
    };

    public TimeSpan? NextRetryDelay(RetryContext retryContext)
    {
        return retryContext.PreviousRetryCount < _delays.Length
            ? _delays[retryContext.PreviousRetryCount]
            : TimeSpan.FromSeconds(60);
    }
}

// ==========================================================
// 6. DATA TRANSFER OBJECTS
// ==========================================================

public class TaskMoveRequest
{
    public string TaskId { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public TaskStatus NewStatus { get; set; }
    public int NewOrder { get; set; }
    public string UserId { get; set; } = string.Empty;
}

public class TaskMoveResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public TaskStatus OldStatus { get; set; }
    public TaskStatus NewStatus { get; set; }
    public Task? Task { get; set; }
}

public class TaskUpdateResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public Task? Task { get; set; }
}

public class TaskMovedEvent
{
    public string TaskId { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public TaskStatus OldStatus { get; set; }
    public TaskStatus NewStatus { get; set; }
    public string MovedByUserId { get; set; } = string.Empty;
    public string MovedByUserName { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public class UserJoinedProjectEvent
{
    public string ProjectId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public class UserLeftProjectEvent
{
    public string ProjectId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public class TaskAssignedEvent
{
    public string TaskId { get; set; } = string.Empty;
    public string AssignedUserId { get; set; } = string.Empty;
    public string AssignedByUserId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public class TaskDeletedEvent
{
    public string TaskId { get; set; } = string.Empty;
    public string DeletedByUserId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public enum TaskStatus
{
    ToDo,
    InProgress,
    InReview,
    Done
}

// ==========================================================
// 7. SERVICE INTERFACES
// ==========================================================

public interface IKanbanHub
{
}

public interface ITaskService
{
    Task<TaskMoveResult> MoveTaskAsync(TaskMoveRequest request);
    Task<TaskUpdateResult> AssignTaskAsync(string taskId, string assignedUserId, string currentUserId);
    Task<bool> DeleteTaskAsync(string taskId, string userId);
}

public interface IProjectService
{
    Task<bool> CanUserAccessProject(string userId, string projectId);
}

public interface IJwtService
{
    Task<string> GenerateTokenAsync(string userId, IEnumerable<string> roles, IEnumerable<Claim> claims);
    Task<bool> ValidateTokenAsync(string token);
}

// ==========================================================
// 8. BLAZOR SERVER INTERFACES
// ==========================================================

public interface IKanbanHubService
{
    Task ConnectAsync();
    Task DisconnectAsync();
    Task JoinProjectAsync(string projectId);
    Task LeaveProjectAsync(string projectId);
    Task<TaskMoveResult> MoveTaskAsync(TaskMoveRequest request);
    Task<TaskUpdateResult> AssignTaskAsync(string taskId, string assignedUserId);

    event Func<TaskMovedEvent, Task>? OnTaskMoved;
    event Func<UserJoinedProjectEvent, Task>? OnUserJoined;
    event Func<UserLeftProjectEvent, Task>? OnUserLeft;
    event Func<TaskAssignedEvent, Task>? OnTaskAssigned;
    event Func<TaskDeletedEvent, Task>? OnTaskDeleted;
}

public interface IJwtTokenService
{
    Task<string> GetTokenAsync();
    Task<bool> RefreshTokenAsync();
    Task<string> GetAccessTokenForHubAsync();
}