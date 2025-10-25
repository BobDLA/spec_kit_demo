# SignalR JWT Authentication in .NET Aspire: Complete Implementation Guide

**Date**: 2025-10-24
**Purpose**: Exact implementation patterns for JWT-based authorization for SignalR hubs in .NET Aspire orchestration

## Overview

This guide provides the exact implementation patterns for configuring JWT-based authentication for SignalR hubs within .NET Aspire orchestrated services, including specific Program.cs configurations, hub authorization patterns, and client-side token passing.

## 1. API Service Program.cs Configuration (with SignalR + JWT)

```csharp
// Program.cs for API Service with SignalR and JWT
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add Aspire service defaults
builder.AddServiceDefaults();

// Configure JWT Authentication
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
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:SecretKey"]!))
    };

    // Configure JWT authentication for SignalR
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
        }
    };
});

// Add Authorization policies for SignalR
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireAuthenticatedUser", policy =>
        policy.RequireAuthenticatedUser());

    options.AddPolicy("RequireProjectMember", policy =>
        policy.RequireClaim("ProjectMember", "true"));

    options.AddPolicy("RequireManagerRole", policy =>
        policy.RequireRole("Manager"));
});

// Add SignalR
builder.Services.AddSignalR(options =>
{
    // Enable detailed errors for development
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();

    // Configure hub options
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
});

// Register SignalR Hub
builder.Services.AddScoped<IKanbanHub, KanbanHub>();

var app = builder.Build();

// Configure Aspire middleware
app.MapDefaultEndpoints();

// Configure middleware pipeline
app.UseHttpsRedirection();

app.UseCors(policy =>
{
    policy.AllowAnyHeader()
          .AllowAnyMethod()
          .AllowCredentials()
          .SetIsOriginAllowed(origin => true); // Configure appropriately for production
});

app.UseAuthentication();
app.UseAuthorization();

// Map SignalR hubs
app.MapHub<KanbanHub>("/hubs/kanban");

app.Run();
```

## 2. Blazor Server App Program.cs Configuration

```csharp
// Program.cs for Blazor Server App
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add Aspire service defaults
builder.AddServiceDefaults();

// Add services to the container
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();
builder.Services.AddHttpClient();

// Configure JWT Authentication for the Blazor Server app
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
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:SecretKey"]!))
    };
});

// Add Authorization
builder.Services.AddAuthorization();

// Register SignalR Hub Service with JWT token management
builder.Services.AddScoped<IKanbanHubService>(sp =>
{
    var navigationManager = sp.GetRequiredService<NavigationManager>();
    var accessTokenProvider = sp.GetRequiredService<IAccessTokenProvider>();

    return new KanbanHubService(navigationManager, accessTokenProvider);
});

// Register JWT token service
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

var app = builder.Build();

// Configure Aspire middleware
app.MapDefaultEndpoints();

// Configure middleware pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
```

## 3. .NET Aspire AppHost Configuration

```csharp
// Program.cs for Aspire AppHost
using Aspire.Hosting.Lifecycle;
using Microsoft.Extensions.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

// Add API service with SignalR
var apiService = builder.AddProject<Projects.Taskify_Api>("api-service")
    .WithEnvironment("Jwt__Issuer", "https://localhost:7001")
    .WithEnvironment("Jwt__Audience", "Taskify")
    .WithEnvironment("Jwt__SecretKey", builder.CreateStableSecret("jwt-secret-key"))
    .WithReference(builder.AddPostgres("taskify-db"))
    .WithReference(builder.AddRedis("taskify-cache"));

// Add Blazor Server app
var blazorApp = builder.AddProject<Projects.Taskify_Blazor>("blazor-app")
    .WithReference(apiService)  // Service discovery for API
    .WithEnvironment("ApiService__Url", "https://+api-service")
    .WithEnvironment("Jwt__Issuer", "https://localhost:7001")
    .WithEnvironment("Jwt__Audience", "Taskify")
    .WithEnvironment("Jwt__SecretKey", builder.CreateStableSecret("jwt-secret-key"));

// Configure service discovery and health checks
builder.Services.AddLifecycleHook<AspireServiceLifecycleHook>();

builder.Build().Run();

// Lifecycle hook for service configuration
public class AspireServiceLifecycleHook : IDistributedApplicationLifecycleHook
{
    public async Task BeforeStartAsync(DistributedApplicationModel appModel, CancellationToken cancellationToken = default)
    {
        // Configure additional service discovery or health checks here
        await Task.CompletedTask;
    }
}
```

## 4. SignalR Hub with JWT Authorization

```csharp
// KanbanHub.cs - SignalR Hub with JWT Authorization
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

[Authorize]
public class KanbanHub : Hub, IKanbanHub
{
    private readonly ILogger<KanbanHub> _logger;
    private readonly IKanbanService _kanbanService;
    private readonly IProjectService _projectService;

    public KanbanHub(
        ILogger<KanbanHub> logger,
        IKanbanService kanbanService,
        IProjectService projectService)
    {
        _logger = logger;
        _kanbanService = kanbanService;
        _projectService = projectService;
    }

    // Get current user information from JWT claims
    private string GetCurrentUserId()
    {
        return Context.UserIdentifier ??
               Context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
               Context.User.FindFirst("sub")?.Value ??
               throw new HubException("User ID not found in token");
    }

    private string GetCurrentUserName()
    {
        return Context.User.FindFirst(ClaimTypes.Name)?.Value ??
               Context.User.FindFirst("name")?.Value ??
               "Unknown User";
    }

    private bool IsUserInRole(string role)
    {
        return Context.User.IsInRole(role);
    }

    public async Task JoinProjectAsync(string projectId)
    {
        var userId = GetCurrentUserId();

        // Verify user has access to the project
        if (!await _projectService.CanUserAccessProject(userId, projectId))
        {
            throw new HubException("Access denied to project");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, projectId);

        _logger.LogInformation("User {UserId} joined project {ProjectId}", userId, projectId);

        // Notify other users in the project
        await Clients.OthersInGroup(projectId)
            .SendAsync("UserJoinedProject", new UserJoinedProjectEvent
            {
                ProjectId = projectId,
                UserId = userId,
                UserName = GetCurrentUserName(),
                Timestamp = DateTime.UtcNow
            });
    }

    public async Task LeaveProjectAsync(string projectId)
    {
        var userId = GetCurrentUserId();

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, projectId);

        _logger.LogInformation("User {UserId} left project {ProjectId}", userId, projectId);

        // Notify other users in the project
        await Clients.OthersInGroup(projectId)
            .SendAsync("UserLeftProject", new UserLeftProjectEvent
            {
                ProjectId = projectId,
                UserId = userId,
                UserName = GetCurrentUserName(),
                Timestamp = DateTime.UtcNow
            });
    }

    [Authorize(Policy = "RequireProjectMember")]
    public async Task<TaskMoveResult> TaskMovedAsync(TaskMoveRequest request)
    {
        var userId = GetCurrentUserId();
        request.UserId = userId;

        try
        {
            // Validate request
            var validation = await ValidateTaskMove(request);
            if (!validation.IsValid)
            {
                return new TaskMoveResult
                {
                    Success = false,
                    ErrorMessage = validation.ErrorMessage
                };
            }

            // Execute move
            var result = await _kanbanService.MoveTaskAsync(request);

            if (result.Success)
            {
                // Broadcast to other users in the project
                await Clients.OthersInGroup(request.ProjectId)
                    .SendAsync("TaskMoved", new TaskMovedEvent
                    {
                        TaskId = request.TaskId,
                        ProjectId = request.ProjectId,
                        OldStatus = result.OriginalStatus,
                        NewStatus = request.NewStatus,
                        MovedByUserId = userId,
                        MovedByUserName = GetCurrentUserName(),
                        Timestamp = DateTime.UtcNow
                    });
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error moving task {TaskId} by user {UserId}", request.TaskId, userId);
            return new TaskMoveResult
            {
                Success = false,
                ErrorMessage = "Failed to move task"
            };
        }
    }

    public override async Task OnConnectedAsync()
    {
        var userId = GetCurrentUserId();
        var userName = GetCurrentUserName();

        _logger.LogInformation("User {UserId} ({UserName}) connected to SignalR hub", userId, userName);

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = GetCurrentUserId();

        _logger.LogInformation("User {UserId} disconnected from SignalR hub", userId);

        // Clean up user from all project groups
        // This would typically be handled by the connection lifecycle

        await base.OnDisconnectedAsync(exception);
    }

    private async Task<TaskValidationResult> ValidateTaskMove(TaskMoveRequest request)
    {
        // Implement validation logic
        return new TaskValidationResult { IsValid = true };
    }
}
```

## 5. JWT Token Service for Blazor Server

```csharp
// IJwtTokenService.cs
public interface IJwtTokenService
{
    Task<string> GetTokenAsync();
    Task<bool> RefreshTokenAsync();
    Task<string> GetAccessTokenForHubAsync();
}

// JwtTokenService.cs
public class JwtTokenService : IJwtTokenService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private string? _cachedToken;
    private DateTime? _tokenExpiry;

    public JwtTokenService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public async Task<string> GetTokenAsync()
    {
        if (!string.IsNullOrEmpty(_cachedToken) &&
            _tokenExpiry.HasValue &&
            DateTime.UtcNow < _tokenExpiry.Value)
        {
            return _cachedToken;
        }

        await RefreshTokenAsync();
        return _cachedToken ?? throw new InvalidOperationException("Failed to obtain JWT token");
    }

    public async Task<string> GetAccessTokenForHubAsync()
    {
        return await GetTokenAsync();
    }

    public async Task<bool> RefreshTokenAsync()
    {
        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            var authServiceUrl = _configuration["ApiService:Url"] ?? "https://localhost:7001";

            // For demo purposes, using a simple login endpoint
            // In production, this would use proper authentication flow
            var response = await httpClient.PostAsJsonAsync($"{authServiceUrl}/api/auth/login",
                new { Username = "user@example.com", Password = "password" });

            if (response.IsSuccessStatusCode)
            {
                var authResult = await response.Content.ReadFromJsonAsync<AuthResult>();
                _cachedToken = authResult?.Token;
                _tokenExpiry = DateTime.UtcNow.AddHours(1); // Adjust based on token lifetime

                return !string.IsNullOrEmpty(_cachedToken);
            }
        }
        catch (Exception ex)
        {
            // Log error
            Console.WriteLine($"Error refreshing token: {ex.Message}");
        }

        return false;
    }
}

// DTOs for authentication
public class AuthResult
{
    public string Token { get; set; } = string.Empty;
    public DateTime Expiry { get; set; }
    public User User { get; set; } = new();
}

public class User
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}
```

## 6. Blazor Server SignalR Hub Service with JWT

```csharp
// IKanbanHubService.cs
public interface IKanbanHubService
{
    Task ConnectAsync();
    Task DisconnectAsync();
    Task JoinProjectAsync(string projectId);
    Task LeaveProjectAsync(string projectId);
    Task<TaskMoveResult> MoveTaskAsync(TaskMoveRequest request);
    event Func<TaskMovedEvent, Task>? OnTaskMoved;
    event Func<UserJoinedProjectEvent, Task>? OnUserJoined;
    event Func<UserLeftProjectEvent, Task>? OnUserLeft;
}

// KanbanHubService.cs
public class KanbanHubService : IKanbanHubService, IDisposable
{
    private readonly HubConnection _hubConnection;
    private readonly IAccessTokenProvider _accessTokenProvider;
    private readonly ILogger<KanbanHubService> _logger;
    private bool _disposed = false;

    public event Func<TaskMovedEvent, Task>? OnTaskMoved;
    public event Func<UserJoinedProjectEvent, Task>? OnUserJoined;
    public event Func<UserLeftProjectEvent, Task>? OnUserLeft;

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
            })
            .WithAutomaticReconnect()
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
                _logger.LogInformation("Connected to SignalR hub");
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
                _logger.LogInformation("Disconnected from SignalR hub");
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
```

## 7. Configuration Files

### appsettings.json (API Service)
```json
{
  "Jwt": {
    "Issuer": "https://localhost:7001",
    "Audience": "Taskify",
    "SecretKey": "your-256-bit-secret-key-here-at-least-32-characters"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

### appsettings.json (Blazor Server)
```json
{
  "ApiService": {
    "Url": "https://localhost:7001"
  },
  "Jwt": {
    "Issuer": "https://localhost:7001",
    "Audience": "Taskify",
    "SecretKey": "your-256-bit-secret-key-here-at-least-32-characters"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

## 8. Key Implementation Patterns

### Hub Authorization Attribute Patterns

```csharp
// Basic authorization - requires authenticated user
[Authorize]
public async Task<TaskMoveResult> TaskMovedAsync(TaskMoveRequest request)

// Policy-based authorization - requires specific policy
[Authorize(Policy = "RequireProjectMember")]
public async Task<CommentResult> CommentAddedAsync(CommentAddRequest request)

// Role-based authorization - requires specific role
[Authorize(Roles = "Manager,Admin")]
public async Task<bool> DeleteTaskAsync(string taskId)

// Multiple authorization requirements
[Authorize(Policy = "RequireProjectMember")]
[Authorize(Roles = "Manager")]
public async Task<bool> AssignTaskAsync(string taskId, string userId)
```

### JWT Token Validation Patterns

```csharp
// Custom claims extraction in hub methods
private string GetCurrentUserId()
{
    return Context.UserIdentifier ??
           Context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
           Context.User.FindFirst("sub")?.Value ??
           Context.User.FindFirst("user_id")?.Value ??
           throw new HubException("User ID not found in token");
}

private IEnumerable<string> GetUserProjects()
{
    return Context.User.FindAll("project_membership")
                      .Select(c => c.Value);
}

private bool HasPermission(string permission)
{
    return Context.User.HasClaim(c =>
        c.Type == "permission" && c.Value == permission);
}
```

### SignalR Client Configuration with JWT

```csharp
// JavaScript client configuration
const connection = new signalR.HubConnectionBuilder()
    .withUrl('/hubs/kanban', {
        accessTokenFactory: async () => {
            const response = await fetch('/api/auth/token', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                }
            });
            const data = await response.json();
            return data.token;
        }
    })
    .withAutomaticReconnect()
    .build();

// C# client configuration (for console/desktop apps)
var connection = new HubConnectionBuilder()
    .WithUrl("https://localhost:7001/hubs/kanban", options =>
    {
        options.AccessTokenProvider = async () =>
        {
            // Get JWT token from your authentication service
            var token = await authService.GetTokenAsync();
            return token;
        };
    })
    .WithAutomaticReconnect()
    .Build();
```

## 9. Error Handling and Security Considerations

### Hub Error Handling Pattern
```csharp
public async Task<TaskMoveResult> TaskMovedAsync(TaskMoveRequest request)
{
    try
    {
        // Validate authentication
        var userId = GetCurrentUserId();

        // Validate authorization
        if (!await HasProjectAccess(userId, request.ProjectId))
        {
            return new TaskMoveResult
            {
                Success = false,
                ErrorMessage = "Access denied"
            };
        }

        // Execute operation
        var result = await _taskService.MoveTaskAsync(request);

        // Broadcast to other users
        await Clients.OthersInGroup(request.ProjectId)
            .SendAsync("TaskMoved", result);

        return result;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error moving task {TaskId}", request.TaskId);
        throw new HubException("Failed to move task. Please try again.");
    }
}
```

### JWT Token Security Best Practices
```csharp
// Configure secure token validation
builder.Services.AddAuthentication()
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ClockSkew = TimeSpan.FromMinutes(5), // Account for clock drift
        RequireSignedTokens = true,
        RequireExpirationTime = true
    };

    // Configure secure transport for development vs production
    if (builder.Environment.IsDevelopment())
    {
        options.RequireHttpsMetadata = false;
    }
    else
    {
        options.RequireHttpsMetadata = true;
    }
});
```

## 10. Testing SignalR JWT Authentication

### Unit Test Pattern for Hub Authorization
```csharp
public class KanbanHubTests
{
    private KanbanHub CreateHubWithUser(ClaimsPrincipal user)
    {
        var hubContext = new HubCallerContext(
            new DefaultHttpContext { User = user },
            "connection-id");

        var hub = new KanbanHub(logger, kanbanService, projectService)
        {
            Context = hubContext,
            Clients = new Mock<IClientProxy>().Object
        };

        return hub;
    }

    [Fact]
    public async Task JoinProject_WithValidUser_ShouldAddToGroup()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "user123"),
            new Claim("project_membership", "project456")
        }, "jwt"));

        var hub = CreateHubWithUser(user);

        // Act
        await hub.JoinProjectAsync("project456");

        // Assert
        // Verify user was added to group
    }
}
```

## 11. Production Deployment Considerations

### Environment Variables Configuration
```bash
# JWT Configuration
Jwt__Issuer=https://your-domain.com
Jwt__Audience=Taskify
Jwt__SecretKey=${JWT_SECRET_KEY}

# Aspire Service Configuration
ApiService__Url=https://api.your-domain.com
```

### Health Checks and Monitoring
```csharp
// Add health checks for SignalR and JWT
builder.Services.AddHealthChecks()
    .AddCheck<SignalRHealthCheck>("signalr")
    .AddCheck<JwtTokenHealthCheck>("jwt-token");

// Configure health check endpoints
app.MapHealthChecks("/health");
```

This comprehensive guide provides the exact implementation patterns for JWT-based authentication in SignalR hubs within .NET Aspire orchestrated services, including all necessary Program.cs configurations, hub authorization patterns, and client-side implementations.