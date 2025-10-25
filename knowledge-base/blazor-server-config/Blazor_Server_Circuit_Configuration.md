# Blazor Server Circuit Configuration Guide

**Research Summary**: Based on Blazor Server documentation and best practices for collaborative applications

## Circuit Configuration for Collaborative Kanban Applications

### 1. Program.cs Configuration

```csharp
// Configure Blazor Server with memory optimization settings
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        // JavaScript interop timeout
        options.JSInteropDefaultCallTimeout = TimeSpan.FromSeconds(80);

        // Circuit disposal settings for memory management
        options.DisconnectedCircuitMaxRetained = 50;      // Reduced from default 100
        options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(2); // Reduced from 3 minutes

        // Circuit state persistence settings
        options.PersistedCircuitInMemoryMaxRetained = 200; // Limit persisted circuits
        options.PersistedCircuitInMemoryRetentionPeriod = TimeSpan.FromHours(1); // 1 hour retention
    })
    .AddHubOptions(options =>
    {
        // SignalR configuration for better memory management
        options.ClientTimeoutInterval = TimeSpan.FromSeconds(45);        // 45 seconds
        options.HandshakeTimeout = TimeSpan.FromSeconds(20);             // 20 seconds
        options.KeepAliveInterval = TimeSpan.FromSeconds(15);            // 15 seconds
        options.StatefulReconnectBufferSize = 512;                       // 512 bytes buffer

        // Disable detailed errors in production for security
        options.EnableDetailedErrors = builder.Environment.IsDevelopment();
    });
```

### 2. Client-Side Circuit Management

```javascript
// wwwroot/js/circuit-manager.js
class CircuitManager {
    constructor() {
        this.isPaused = false;
        this.setupVisibilityHandling();
        this.setupCircuitEventHandlers();
    }

    setupVisibilityHandling() {
        // Pause circuit when tab is hidden to save server resources
        document.addEventListener('visibilitychange', () => {
            if (document.visibilityState === 'hidden' && !this.isPaused) {
                if (window.Blazor) {
                    window.Blazor.pause();
                    this.isPaused = true;
                }
            } else if (document.visibilityState === 'visible' && this.isPaused) {
                if (window.Blazor) {
                    window.Blazor.resume();
                    this.isPaused = false;
                }
            }
        });
    }

    setupCircuitEventHandlers() {
        if (window.Blazor) {
            window.Blazor.start({
                reconnectionHandler: {
                    onConnectionDown: (options, error) => {
                        console.error('Circuit connection lost:', error);
                        this.notifyUser('Connection lost. Attempting to reconnect...');
                    },
                    onConnectionUp: () => {
                        console.log('Circuit connection restored');
                        this.notifyUser('Connection restored!', 'success');
                    }
                }
            });
        }
    }

    notifyUser(message, type = 'warning') {
        // Create toast notification
        const toast = document.createElement('div');
        toast.className = `toast toast-${type}`;
        toast.textContent = message;
        document.body.appendChild(toast);

        setTimeout(() => toast.remove(), 5000);
    }
}

// Initialize circuit manager
const circuitManager = new CircuitManager();
```

### 3. Component Base Class with Proper Disposal

```csharp
public abstract class KanbanComponentBase : ComponentBase, IDisposable, IAsyncDisposable
{
    [Inject] protected IJSRuntime JS { get; set; } = default!;
    [Inject] protected ILogger<KanbanComponentBase> Logger { get; set; } = default!;

    private readonly CancellationTokenSource _cancellationTokenSource = new();
    private readonly List<IDisposable> _disposables = new();
    private readonly List<IAsyncDisposable> _asyncDisposables = new();
    private bool _disposed = false;

    protected CancellationToken Token => _cancellationTokenSource.Token;

    protected void RegisterDisposable(IDisposable disposable)
    {
        _disposables.Add(disposable);
    }

    protected void RegisterAsyncDisposable(IAsyncDisposable asyncDisposable)
    {
        _asyncDisposables.Add(asyncDisposable);
    }

    protected Timer? CreateTimer(TimerCallback callback, TimeSpan interval, TimeSpan dueTime = default)
    {
        var timer = new Timer(callback, null, dueTime, interval);
        RegisterDisposable(timer);
        return timer;
    }

    protected async Task<T?> CreateJSModuleAsync<T>(string modulePath) where T : class, IJSObjectReference
    {
        if (!OperatingSystem.IsBrowser())
            return null;

        try
        {
            var module = await JS.InvokeAsync<T>("import", modulePath);
            RegisterAsyncDisposable(module);
            return module;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to load JavaScript module: {ModulePath}", modulePath);
            return null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        try
        {
            _cancellationTokenSource.Cancel();

            // Dispose async resources first
            foreach (var asyncDisposable in _asyncDisposables)
            {
                try
                {
                    await asyncDisposable.DisposeAsync();
                }
                catch (JSDisconnectedException)
                {
                    // Expected in server-side Blazor
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, "Error disposing async resource in {ComponentName}", GetType().Name);
                }
            }

            // Dispose sync resources
            foreach (var disposable in _disposables)
            {
                try
                {
                    disposable.Dispose();
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, "Error disposing sync resource in {ComponentName}", GetType().Name);
                }
            }

            _cancellationTokenSource.Dispose();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error during disposal of {ComponentName}", GetType().Name);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _cancellationTokenSource.Cancel();

        foreach (var disposable in _disposables)
        {
            try
            {
                disposable.Dispose();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error disposing {ComponentName} synchronously", GetType().Name);
            }
        }

        _cancellationTokenSource.Dispose();
    }
}
```

### 4. Kanban Board Component with Circuit Management

```razor
@inherits KanbanComponentBase
@page "/kanban/{projectId:int}"
@inject NavigationManager Navigation
@inject IHubContext<KanbanHub> KanbanHubContext

<h3>Kanban Board - Project @ProjectId</h3>

<div class="kanban-board">
    <!-- Kanban columns with RadzenDropZone components -->
    @foreach (var column in Columns)
    {
        <div class="kanban-column" data-column="@column.Id">
            <h4>@column.Title</h4>
            <div class="tasks-container">
                @foreach (var task in column.Tasks)
                {
                    <div class="task-card @(task.AssignedToUserId == CurrentUserId ? "my-task" : "")"
                         draggable="true"
                         data-task="@task.Id">
                        <h5>@task.Title</h5>
                        <p>@task.Description</p>
                    </div>
                }
            </div>
        </div>
    }
</div>

@code {
    [Parameter] public int ProjectId { get; set; }
    private List<KanbanColumn> Columns { get; set; } = new();
    private HubConnection? _hubConnection;
    private Timer? _refreshTimer;

    protected override async Task OnInitializedAsync()
    {
        // Set up automatic refresh timer
        _refreshTimer = CreateTimer(AutoRefresh,
            TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));

        // Initialize SignalR connection
        _hubConnection = new HubConnectionBuilder()
            .WithUrl(Navigation.ToAbsoluteUri("/kanbanHub"))
            .WithServerTimeout(TimeSpan.FromSeconds(60))
            .WithAutomaticReconnect()
            .Build();

        // Register event handlers
        _hubConnection.On<TaskUpdatedEventArgs>("TaskUpdated", OnTaskUpdated);

        await _hubConnection.StartAsync();

        // Load initial data
        await LoadKanbanData();
    }

    private async void AutoRefresh(object? state)
    {
        if (Token.IsCancellationRequested)
            return;

        try
        {
            await RefreshKanbanData();
            await InvokeAsync(StateHasChanged);
        }
        catch (OperationCanceledException)
        {
            // Expected during disposal
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Auto refresh error");
        }
    }

    private async Task OnTaskUpdated(TaskUpdatedEventArgs args)
    {
        // Update local state when task is modified by another user
        var task = Columns.SelectMany(c => c.Tasks)
                          .FirstOrDefault(t => t.Id == args.TaskId);
        if (task != null)
        {
            task.Title = args.NewTitle;
            task.Description = args.NewDescription;
            task.AssignedToUserId = args.AssignedToUserId;

            await InvokeAsync(StateHasChanged);
        }
    }

    public async void Dispose()
    {
        // Cleanup SignalR connection
        if (_hubConnection != null)
        {
            try
            {
                await _hubConnection.DisposeAsync();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error disposing hub connection");
            }
        }

        // Call base disposal
        base.Dispose();
    }
}
```

### 5. Circuit Monitoring

```csharp
public class KanbanCircuitHandler : CircuitHandler, IDisposable
{
    private readonly ILogger<KanbanCircuitHandler> _logger;
    private readonly Timer _cleanupTimer;
    private readonly ConcurrentDictionary<string, CircuitInfo> _activeCircuits = new();

    public KanbanCircuitHandler(ILogger<KanbanCircuitHandler> logger)
    {
        _logger = logger;

        // Set up periodic cleanup timer
        _cleanupTimer = new Timer(CleanupInactiveCircuits, null,
            TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(5));
    }

    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _activeCircuits.TryAdd(circuit.Id, new CircuitInfo
        {
            Id = circuit.Id,
            CreatedAt = DateTime.UtcNow,
            LastActivity = DateTime.UtcNow
        });

        _logger.LogInformation("Circuit {CircuitId} opened. Total circuits: {Count}",
            circuit.Id, _activeCircuits.Count);

        return Task.CompletedTask;
    }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _activeCircuits.TryRemove(circuit.Id, out _);

        _logger.LogInformation("Circuit {CircuitId} closed. Remaining circuits: {Count}",
            circuit.Id, _activeCircuits.Count);

        return Task.CompletedTask;
    }

    private void CleanupInactiveCircuits(object? state)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-30);

        foreach (var kvp in _activeCircuits)
        {
            if (kvp.Value.LastActivity < cutoff)
            {
                _logger.LogWarning("Circuit {CircuitId} has been inactive since {LastActivity}",
                    kvp.Key, kvp.Value.LastActivity);
            }
        }
    }

    public void Dispose()
    {
        _cleanupTimer?.Dispose();
    }

    private class CircuitInfo
    {
        public string Id { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime LastActivity { get; set; }
    }
}
```

## Key Configuration Points

1. **Circuit Timeout**: 45 seconds for client timeout
2. **Memory Management**: Reduced retained circuits and retention periods
3. **Disposal Patterns**: Proper async/sync disposal with base class
4. **Real-time Integration**: SignalR connection management within circuits
5. **Monitoring**: Circuit handler for tracking active connections

This configuration provides optimal performance for collaborative Kanban applications with many concurrent users.