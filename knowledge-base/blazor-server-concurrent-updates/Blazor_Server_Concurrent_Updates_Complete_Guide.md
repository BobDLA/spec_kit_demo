# Blazor Server Concurrent Updates & State Synchronization Complete Guide

## Overview

This guide provides comprehensive patterns for handling concurrent task updates in Blazor Server applications, specifically for collaborative Kanban boards where multiple users can simultaneously move and update tasks.

## Table of Contents

1. [Core Architecture Patterns](#core-architecture-patterns)
2. [Concurrent Update Handling](#concurrent-update-handling)
3. [Race Condition Prevention](#race-condition-prevention)
4. [Optimistic Updates with Rollback](#optimistic-updates-with-rollback)
5. [SignalR Message Patterns](#signalr-message-patterns)
6. [Component State Management](#component-state-management)
7. [Complete Implementation Example](#complete-implementation-example)

---

## Core Architecture Patterns

### 1. Hub-First Architecture with State Management

```csharp
// Program.cs - Configure SignalR with state management
builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = true;
    options.MaximumParallelInvocationsPerClient = 1;
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
});

// State management service
builder.Services.AddSingleton<KanbanStateManager>();
builder.Services.AddScoped<ConflictResolutionService>();
```

### 2. Centralized State Manager

```csharp
public class KanbanStateManager
{
    private readonly ConcurrentDictionary<string, BoardState> _boardStates = new();
    private readonly ConcurrentDictionary<string, TaskLock> _taskLocks = new();
    private readonly ILogger<KanbanStateManager> _logger;

    public BoardState GetBoardState(string boardId)
    {
        return _boardStates.GetOrAdd(boardId, _ => new BoardState());
    }

    public async Task<bool> TryAcquireTaskLockAsync(string taskId, string userId, TimeSpan timeout)
    {
        var lockKey = $"task_{taskId}";
        var lockObj = _taskLocks.GetOrAdd(lockKey, _ => new TaskLock());

        return await lockObj.TryAcquireAsync(userId, timeout);
    }

    public void ReleaseTaskLock(string taskId, string userId)
    {
        var lockKey = $"task_{taskId}";
        if (_taskLocks.TryGetValue(lockKey, out var lockObj))
        {
            lockObj.Release(userId);
        }
    }
}

public class TaskLock
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private volatile string _currentHolder;

    public async Task<bool> TryAcquireAsync(string userId, TimeSpan timeout)
    {
        if (_currentHolder == userId) return true;

        if (await _semaphore.WaitAsync(timeout))
        {
            _currentHolder = userId;
            return true;
        }
        return false;
    }

    public void Release(string userId)
    {
        if (_currentHolder == userId)
        {
            _currentHolder = null;
            _semaphore.Release();
        }
    }
}
```

---

## Concurrent Update Handling

### 1. SignalR Hub with Conflict Detection

```csharp
[Authorize]
public class KanbanHub : Hub
{
    private readonly KanbanStateManager _stateManager;
    private readonly ConflictResolutionService _conflictResolver;
    private readonly ITaskRepository _taskRepository;

    public async Task<MoveTaskResult> MoveTaskAsync(MoveTaskRequest request)
    {
        var boardState = _stateManager.GetBoardState(request.BoardId);
        var currentTask = await _taskRepository.GetAsync(request.TaskId);

        // Acquire lock to prevent concurrent modifications
        var lockAcquired = await _stateManager.TryAcquireTaskLockAsync(
            request.TaskId, Context.UserIdentifier, TimeSpan.FromSeconds(5));

        if (!lockAcquired)
        {
            return new MoveTaskResult
            {
                Success = false,
                ConflictType = ConflictType.LockFailed,
                Message = "Task is being modified by another user"
            };
        }

        try
        {
            // Check for version conflicts
            if (request.ExpectedVersion != currentTask.Version)
            {
                var conflict = await _conflictResolver.ResolveConflictAsync(
                    currentTask, request, Context.UserIdentifier);

                return new MoveTaskResult
                {
                    Success = false,
                    ConflictType = ConflictType.VersionMismatch,
                    ConflictData = conflict,
                    CurrentTaskState = currentTask
                };
            }

            // Apply optimistic update
            currentTask.Status = request.NewStatus;
            currentTask.Position = request.NewPosition;
            currentTask.Version++;
            currentTask.ModifiedBy = Context.UserIdentifier;
            currentTask.ModifiedAt = DateTime.UtcNow;

            await _taskRepository.UpdateAsync(currentTask);

            // Update board state
            boardState.UpdateTask(currentTask);

            // Broadcast to all clients
            await Clients.Group(request.BoardId)
                .SendAsync("TaskMoved", new TaskMovedEvent
                {
                    TaskId = currentTask.Id,
                    OldStatus = request.OldStatus,
                    NewStatus = request.NewStatus,
                    NewPosition = request.NewPosition,
                    Version = currentTask.Version,
                    ModifiedBy = Context.UserIdentifier,
                    ModifiedAt = currentTask.ModifiedAt
                });

            return new MoveTaskResult { Success = true, Task = currentTask };
        }
        finally
        {
            _stateManager.ReleaseTaskLock(request.TaskId, Context.UserIdentifier);
        }
    }

    public override async Task OnConnectedAsync()
    {
        var boardId = Context.GetHttpContext().Request.Query["boardId"].ToString();
        if (!string.IsNullOrEmpty(boardId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, boardId);

            var boardState = _stateManager.GetBoardState(boardId);
            await Clients.Caller.SendAsync("BoardStateInitialized", boardState);
        }

        await base.OnConnectedAsync();
    }
}
```

### 2. Conflict Resolution Service

```csharp
public class ConflictResolutionService
{
    public async Task<ConflictResolution> ResolveConflictAsync(
        TaskEntity currentTask,
        MoveTaskRequest request,
        string userId)
    {
        var resolution = new ConflictResolution();

        // Check if the conflict is resolvable
        if (IsConflictingMove(currentTask, request))
        {
            // Check if current user's move is more recent
            if (request.Timestamp > currentTask.ModifiedAt)
            {
                resolution.ResolutionType = ConflictResolutionType.ForceUpdate;
                resolution.RecommendedAction = "Your move is more recent, apply changes";
            }
            else
            {
                resolution.ResolutionType = ConflictResolutionType.ShowConflict;
                resolution.RecommendedAction = "Another user has more recent changes";
                resolution.ConflictingTask = currentTask;
            }
        }
        else
        {
            // Moves are to different positions, can be merged
            resolution.ResolutionType = ConflictResolutionType.AutoMerge;
            resolution.RecommendedAction = "Changes can be merged automatically";
        }

        return resolution;
    }

    private bool IsConflictingMove(TaskEntity currentTask, MoveTaskRequest request)
    {
        return currentTask.Status != request.OldStatus ||
               Math.Abs(currentTask.Position - request.NewPosition) < 0.1;
    }
}
```

---

## Race Condition Prevention

### 1. Entity-Level Concurrency Tokens

```csharp
public class TaskEntity
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public string Status { get; set; }
    public float Position { get; set; }
    public string AssignedTo { get; set; }
    public DateTime ModifiedAt { get; set; }
    public string ModifiedBy { get; set; }

    // RowVersion for EF Core concurrency
    [Timestamp]
    public byte[] RowVersion { get; set; }

    // Custom version for business logic
    public int Version { get; set; }

    // Last known state for conflict resolution
    public string LastKnownStatus { get; set; }
    public float LastKnownPosition { get; set; }
}
```

### 2. Repository with Concurrency Handling

```csharp
public class TaskRepository
{
    private readonly AppDbContext _context;
    private readonly ILogger<TaskRepository> _logger;

    public async Task<TaskEntity> UpdateAsync(TaskEntity task)
    {
        try
        {
            _context.Tasks.Update(task);
            await _context.SaveChangesAsync();
            return task;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning("Concurrency conflict detected for task {TaskId}", task.Id);

            var databaseEntry = ex.Entries.Single();
            var databaseValues = await databaseEntry.GetDatabaseValuesAsync();
            var clientValues = (TaskEntity)databaseEntry.Entity;

            // Create conflict resolution data
            var conflict = new ConcurrencyConflict
            {
                DatabaseValues = (TaskEntity)databaseValues.ToObject(),
                ClientValues = clientValues,
                TaskId = task.Id
            };

            throw new ConcurrencyException("Concurrency conflict detected", conflict);
        }
    }

    public async Task<TaskEntity> GetWithTrackingAsync(Guid taskId)
    {
        return await _context.Tasks
            .AsTracking()
            .FirstOrDefaultAsync(t => t.Id == taskId);
    }
}
```

---

## Optimistic Updates with Rollback

### 1. Blazor Component with Optimistic Updates

```razor
@implements IDisposable
@inject IJSRuntime JSRuntime
@inject KanbanHubClient HubClient

<div class="kanban-column" @ondrop="HandleDrop" @ondragover="HandleDragOver">
    <h3>@Column.Title</h3>

    @foreach (var task in Tasks.Where(t => t.Status == Column.Status))
    {
        <div class="task-card"
             draggable="true"
             @ondragstart="@(() => HandleDragStart(task))"
             @ondragend="@(() => HandleDragEnd(task))"
             style="opacity: @(task.Id == draggedTask?.Id ? 0.5 : 1.0);">

            <div class="task-content">
                <h4>@task.Title</h4>
                <p>Assigned to: @task.AssignedTo</p>
                <small>Version: @task.Version</small>
            </div>

            @if (pendingUpdates.Contains(task.Id))
            {
                <div class="pending-indicator">
                    <span class="spinner"></span> Updating...
                </div>
            }

            @if (conflictedTasks.Contains(task.Id))
            {
                <div class="conflict-indicator">
                    <button @onclick="() => ResolveConflict(task)">Resolve Conflict</button>
                </div>
            }
        </div>
    }
</div>

@code {
    [Parameter] public KanbanColumn Column { get; set; }
    [Parameter] public List<TaskEntity> Tasks { get; set; }
    [Parameter] public EventCallback<TaskEntity> OnTaskMoved { get; set; }

    private TaskEntity draggedTask;
    private HashSet<Guid> pendingUpdates = new();
    private HashSet<Guid> conflictedTasks = new();
    private Dictionary<Guid, TaskEntity> taskSnapshots = new();

    private void HandleDragStart(TaskEntity task)
    {
        draggedTask = task;
        // Store snapshot for potential rollback
        taskSnapshots[task.Id] = new TaskEntity
        {
            Id = task.Id,
            Status = task.Status,
            Position = task.Position,
            Version = task.Version
        };
    }

    private async Task HandleDrop(DragEventArgs e)
    {
        if (draggedTask == null) return;

        var oldStatus = draggedTask.Status;
        var newStatus = Column.Status;

        if (oldStatus == newStatus) return;

        // Optimistic update - update UI immediately
        var originalTask = Tasks.First(t => t.Id == draggedTask.Id);
        var snapshot = taskSnapshots[draggedTask.Id];

        pendingUpdates.Add(draggedTask.Id);

        // Update UI optimistically
        originalTask.Status = newStatus;
        originalTask.Position = GetNextPosition();
        originalTask.Version++;

        try
        {
            var request = new MoveTaskRequest
            {
                TaskId = draggedTask.Id,
                BoardId = Column.BoardId,
                OldStatus = oldStatus,
                NewStatus = newStatus,
                NewPosition = originalTask.Position,
                ExpectedVersion = snapshot.Version,
                Timestamp = DateTime.UtcNow
            };

            var result = await HubClient.MoveTaskAsync(request);

            if (!result.Success)
            {
                // Rollback on failure
                await RollbackTaskUpdate(originalTask, snapshot);

                if (result.ConflictType == ConflictType.VersionMismatch)
                {
                    conflictedTasks.Add(originalTask.Id);
                    await ShowConflictDialog(result.ConflictData);
                }
                else
                {
                    await ShowErrorMessage(result.Message);
                }
            }
            else
            {
                // Update with server response
                originalTask.Version = result.Task.Version;
                originalTask.ModifiedAt = result.Task.ModifiedAt;
                originalTask.ModifiedBy = result.Task.ModifiedBy;

                await OnTaskMoved.InvokeAsync(result.Task);
            }
        }
        catch (Exception ex)
        {
            await RollbackTaskUpdate(originalTask, snapshot);
            await ShowErrorMessage($"Failed to move task: {ex.Message}");
        }
        finally
        {
            pendingUpdates.Remove(originalTask.Id);
            taskSnapshots.Remove(originalTask.Id);
        }
    }

    private async Task RollbackTaskUpdate(TaskEntity task, TaskEntity snapshot)
    {
        task.Status = snapshot.Status;
        task.Position = snapshot.Position;
        task.Version = snapshot.Version;

        StateHasChanged();

        await JSRuntime.InvokeVoidAsync("console.log",
            $"Rolled back task {task.Id} to state {snapshot.Status}:{snapshot.Position}");
    }

    private async Task ResolveConflict(TaskEntity task)
    {
        conflictedTasks.Remove(task.Id);

        // Refresh task state from server
        var updatedTask = await HubClient.GetTaskAsync(task.Id);
        var index = Tasks.FindIndex(t => t.Id == task.Id);
        Tasks[index] = updatedTask;

        StateHasChanged();
    }

    protected override async Task OnInitializedAsync()
    {
        HubClient.OnTaskMoved += HandleRemoteTaskMove;
        HubClient.OnTaskUpdated += HandleRemoteTaskUpdate;

        await base.OnInitializedAsync();
    }

    private async Task HandleRemoteTaskMove(TaskMovedEvent eventData)
    {
        var task = Tasks.FirstOrDefault(t => t.Id == eventData.TaskId);
        if (task != null && !pendingUpdates.Contains(task.Id))
        {
            task.Status = eventData.NewStatus;
            task.Position = eventData.NewPosition;
            task.Version = eventData.Version;
            task.ModifiedBy = eventData.ModifiedBy;
            task.ModifiedAt = eventData.ModifiedAt;

            StateHasChanged();
        }
    }

    public void Dispose()
    {
        HubClient.OnTaskMoved -= HandleRemoteTaskMove;
        HubClient.OnTaskUpdated -= HandleRemoteTaskUpdate;
    }
}
```

### 2. SignalR Client with Automatic Retry

```csharp
public class KanbanHubClient
{
    private readonly HubConnection _hubConnection;
    private readonly ILogger<KanbanHubClient> _logger;

    public event Func<TaskMovedEvent, Task> OnTaskMoved;
    public event Func<TaskUpdatedEvent, Task> OnTaskUpdated;

    public KanbanHubClient(NavigationManager navigationManager, ILogger<KanbanHubClient> logger)
    {
        _logger = logger;
        _hubConnection = new HubConnectionBuilder()
            .WithUrl(navigationManager.ToAbsoluteUri("/kanbanHub"))
            .WithAutomaticReconnect()
            .Build();

        RegisterEventHandlers();
    }

    private void RegisterEventHandlers()
    {
        _hubConnection.On<TaskMovedEvent>("TaskMoved", async (eventData) =>
        {
            _logger.LogInformation("Received task move event: {TaskId} -> {NewStatus}",
                eventData.TaskId, eventData.NewStatus);

            if (OnTaskMoved != null)
            {
                await OnTaskMoved(eventData);
            }
        });

        _hubConnection.On<TaskUpdatedEvent>("TaskUpdated", async (eventData) =>
        {
            if (OnTaskUpdated != null)
            {
                await OnTaskUpdated(eventData);
            }
        });

        _hubConnection.Reconnected += async (connectionId) =>
        {
            _logger.LogInformation("Reconnected to hub with connection ID: {ConnectionId}", connectionId);
            await RefreshBoardState();
        };
    }

    public async Task<MoveTaskResult> MoveTaskAsync(MoveTaskRequest request)
    {
        var maxRetries = 3;
        var retryCount = 0;

        while (retryCount < maxRetries)
        {
            try
            {
                return await _hubConnection.InvokeAsync<MoveTaskResult>("MoveTaskAsync", request);
            }
            catch (Exception ex) when (retryCount < maxRetries - 1)
            {
                retryCount++;
                _logger.LogWarning("Failed to move task {TaskId}, retry {RetryCount}/{MaxRetries}: {Error}",
                    request.TaskId, retryCount, maxRetries, ex.Message);

                await Task.Delay(TimeSpan.FromMilliseconds(500 * retryCount));
            }
        }

        throw new HubException($"Failed to move task after {maxRetries} attempts");
    }

    public async Task<TaskEntity> GetTaskAsync(Guid taskId)
    {
        return await _hubConnection.InvokeAsync<TaskEntity>("GetTaskAsync", taskId);
    }

    public async Task StartAsync()
    {
        if (_hubConnection.State == HubConnectionState.Disconnected)
        {
            await _hubConnection.StartAsync();
        }
    }

    private async Task RefreshBoardState()
    {
        // Request full board refresh after reconnection
        await _hubConnection.InvokeAsync("RefreshBoardState");
    }
}
```

---

## SignalR Message Patterns

### 1. Event-Driven Message Types

```csharp
// Base event type
public abstract record HubEvent
{
    public string EventId { get; } = Guid.NewGuid().ToString();
    public DateTime Timestamp { get; } = DateTime.UtcNow;
    public string UserId { get; init; }
}

// Task movement event
public record TaskMovedEvent : HubEvent
{
    public Guid TaskId { get; init; }
    public string OldStatus { get; init; }
    public string NewStatus { get; init; }
    public float NewPosition { get; init; }
    public int Version { get; init; }
    public string ModifiedBy { get; init; }
    public DateTime ModifiedAt { get; init; }
}

// Task update event
public record TaskUpdatedEvent : HubEvent
{
    public Guid TaskId { get; init; }
    public Dictionary<string, object> ChangedProperties { get; init; }
    public int Version { get; init; }
}

// Conflict notification event
public record ConflictDetectedEvent : HubEvent
{
    public Guid TaskId { get; init; }
    public ConflictType ConflictType { get; init; }
    public TaskEntity ConflictingState { get; init; }
    public string[] ConflictingUsers { get; init; }
}

// Batch update event for performance
public record BatchUpdateEvent : HubEvent
{
    public List<TaskUpdatedEvent> Updates { get; init; } = new();
    public string BoardId { get; init; }
}
```

### 2. Hub with Message Batching

```csharp
public class KanbanHub : Hub
{
    private readonly Timer _batchTimer;
    private readonly List<HubEvent> _pendingEvents = new();
    private readonly object _batchLock = new();

    public KanbanHub()
    {
        _batchTimer = new Timer(ProcessBatch, null, TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(100));
    }

    public async Task NotifyTaskUpdate(TaskUpdatedEvent updateEvent)
    {
        lock (_batchLock)
        {
            _pendingEvents.Add(updateEvent);
        }
    }

    private async void ProcessBatch(object state)
    {
        List<HubEvent> eventsToProcess;

        lock (_batchLock)
        {
            if (_pendingEvents.Count == 0) return;

            eventsToProcess = new List<HubEvent>(_pendingEvents);
            _pendingEvents.Clear();
        }

        // Group events by board for efficient broadcasting
        var eventsByBoard = eventsToProcess
            .OfType<TaskUpdatedEvent>()
            .GroupBy(e => e.ChangedProperties.GetValueOrDefault("BoardId")?.ToString())
            .ToList();

        foreach (var group in eventsByBoard)
        {
            if (!string.IsNullOrEmpty(group.Key))
            {
                var batchEvent = new BatchUpdateEvent
                {
                    BoardId = group.Key,
                    Updates = group.ToList()
                };

                await Clients.Group(group.Key).SendAsync("BatchUpdate", batchEvent);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _batchTimer?.Dispose();
        }
        base.Dispose(disposing);
    }
}
```

---

## Component State Management

### 1. State Container Pattern

```csharp
public class KanbanBoardState
{
    public event Action<TaskEntity> TaskAdded;
    public event Action<TaskEntity> TaskUpdated;
    public event Action<TaskEntity> TaskRemoved;
    public event Action<string> ColumnStateChanged;

    private readonly ConcurrentDictionary<Guid, TaskEntity> _tasks = new();
    private readonly ConcurrentDictionary<string, ColumnState> _columns = new();

    public IReadOnlyDictionary<Guid, TaskEntity> Tasks => _tasks;
    public IReadOnlyDictionary<string, ColumnState> Columns => _columns;

    public void AddOrUpdateTask(TaskEntity task)
    {
        var existingTask = _tasks.GetOrAdd(task.Id, task);

        if (existingTask.Status != task.Status || existingTask.Position != task.Position)
        {
            _tasks[task.Id] = task;
            TaskUpdated?.Invoke(task);
        }
    }

    public void RemoveTask(Guid taskId)
    {
        if (_tasks.TryRemove(taskId, out var task))
        {
            TaskRemoved?.Invoke(task);
        }
    }

    public void UpdateColumnState(string columnId, ColumnState state)
    {
        _columns.AddOrUpdate(columnId, state, (key, oldValue) => state);
        ColumnStateChanged?.Invoke(columnId);
    }

    public List<TaskEntity> GetTasksInColumn(string status)
    {
        return _tasks.Values
            .Where(t => t.Status == status)
            .OrderBy(t => t.Position)
            .ToList();
    }
}
```

### 2. Reactive Component with State Management

```razor
@inject KanbanBoardState BoardState
@inject KanbanHubClient HubClient

@implements IDisposable

<CascadingValue Value="this">
    <div class="kanban-board">
        @foreach (var column in Columns)
        {
            <KanbanColumn Component="@this" Column="@column" />
        }
    </div>
</CascadingValue>

@code {
    [Parameter] public string BoardId { get; set; }

    private List<KanbanColumn> Columns = new();
    private bool isLoading = true;

    protected override async Task OnInitializedAsync()
    {
        BoardState.TaskUpdated += HandleTaskUpdate;
        BoardState.ColumnStateChanged += HandleColumnStateChange;

        await HubClient.StartAsync();
        await LoadBoardData();

        isLoading = false;
    }

    private async Task LoadBoardData()
    {
        var boardData = await HubClient.GetBoardAsync(BoardId);

        Columns = boardData.Columns;

        foreach (var task in boardData.Tasks)
        {
            BoardState.AddOrUpdateTask(task);
        }

        StateHasChanged();
    }

    private void HandleTaskUpdate(TaskEntity task)
    {
        // Only re-render if the task is in a different column
        // This prevents unnecessary re-renders
        InvokeAsync(StateHasChanged);
    }

    private void HandleColumnStateChange(string columnId)
    {
        InvokeAsync(StateHasChanged);
    }

    public async Task<TaskEntity> MoveTaskAsync(TaskEntity task, string newStatus, float newPosition)
    {
        var request = new MoveTaskRequest
        {
            TaskId = task.Id,
            BoardId = BoardId,
            OldStatus = task.Status,
            NewStatus = newStatus,
            NewPosition = newPosition,
            ExpectedVersion = task.Version,
            Timestamp = DateTime.UtcNow
        };

        return await HubClient.MoveTaskAsync(request);
    }

    public void Dispose()
    {
        BoardState.TaskUpdated -= HandleTaskUpdate;
        BoardState.ColumnStateChanged -= HandleColumnStateChange;
    }
}
```

---

## Complete Implementation Example

### 1. Domain Models

```csharp
public record MoveTaskRequest
{
    public Guid TaskId { get; init; }
    public string BoardId { get; init; }
    public string OldStatus { get; init; }
    public string NewStatus { get; init; }
    public float NewPosition { get; init; }
    public int ExpectedVersion { get; init; }
    public DateTime Timestamp { get; init; }
}

public record MoveTaskResult
{
    public bool Success { get; init; }
    public TaskEntity Task { get; init; }
    public ConflictType ConflictType { get; init; }
    public string Message { get; init; }
    public ConflictResolution ConflictData { get; init; }
    public TaskEntity CurrentTaskState { get; init; }
}

public record ConflictResolution
{
    public ConflictResolutionType ResolutionType { get; init; }
    public string RecommendedAction { get; init; }
    public TaskEntity ConflictingTask { get; init; }
    public TaskEntity ProposedTask { get; init; }
}

public enum ConflictType
{
    None,
    VersionMismatch,
    LockFailed,
    ConcurrentModification
}

public enum ConflictResolutionType
{
    ShowConflict,
    ForceUpdate,
    AutoMerge,
    ManualResolution
}
```

### 2. CSS for Visual Feedback

```css
/* Task card states */
.task-card {
    transition: all 0.3s ease;
    cursor: move;
    border: 2px solid #e0e0e0;
    border-radius: 8px;
    padding: 16px;
    margin: 8px 0;
    background: white;
    position: relative;
}

.task-card:hover {
    box-shadow: 0 4px 8px rgba(0,0,0,0.1);
    transform: translateY(-2px);
}

.task-card.dragging {
    opacity: 0.5;
    transform: rotate(5deg);
}

/* Pending update indicator */
.pending-indicator {
    position: absolute;
    top: 8px;
    right: 8px;
    background: #2196F3;
    color: white;
    padding: 4px 8px;
    border-radius: 12px;
    font-size: 12px;
    display: flex;
    align-items: center;
    gap: 4px;
}

.spinner {
    width: 12px;
    height: 12px;
    border: 2px solid #ffffff;
    border-top: 2px solid transparent;
    border-radius: 50%;
    animation: spin 1s linear infinite;
}

@keyframes spin {
    0% { transform: rotate(0deg); }
    100% { transform: rotate(360deg); }
}

/* Conflict indicator */
.conflict-indicator {
    position: absolute;
    top: 8px;
    right: 8px;
    background: #f44336;
    color: white;
    padding: 4px 8px;
    border-radius: 12px;
    font-size: 12px;
}

.conflict-indicator button {
    background: transparent;
    border: none;
    color: white;
    cursor: pointer;
    font-size: 12px;
}

/* Drag and drop zones */
.kanban-column {
    min-height: 400px;
    background: #f5f5f5;
    border-radius: 8px;
    padding: 16px;
    transition: background-color 0.3s ease;
}

.kanban-column.drag-over {
    background: #e3f2fd;
    border: 2px dashed #2196F3;
}

/* Visual feedback for different task states */
.task-card.assigned-to-me {
    border-left: 4px solid #4CAF50;
}

.task-card.modified-by-others {
    border-left: 4px solid #FF9800;
}

.task-card.has-conflicts {
    border-left: 4px solid #f44336;
    animation: pulse 2s infinite;
}

@keyframes pulse {
    0% { box-shadow: 0 0 0 0 rgba(244, 67, 54, 0.7); }
    70% { box-shadow: 0 0 0 10px rgba(244, 67, 54, 0); }
    100% { box-shadow: 0 0 0 0 rgba(244, 67, 54, 0); }
}
```

### 3. Error Handling and Logging

```csharp
public class ConcurrencyException : Exception
{
    public ConcurrencyConflict Conflict { get; }

    public ConcurrencyException(string message, ConcurrencyConflict conflict)
        : base(message)
    {
        Conflict = conflict;
    }
}

public record ConcurrencyConflict
{
    public TaskEntity DatabaseValues { get; init; }
    public TaskEntity ClientValues { get; init; }
    public Guid TaskId { get; init; }
    public Dictionary<string, (object Old, object New)> ConflictingProperties { get; init; }
}

// Enhanced logging
public class KanbanEventLogger
{
    private readonly ILogger<KanbanEventLogger> _logger;

    public void LogTaskMove(string userId, Guid taskId, string fromStatus, string toStatus, bool success)
    {
        if (success)
        {
            _logger.LogInformation("Task {TaskId} moved from {FromStatus} to {ToStatus} by user {UserId}",
                taskId, fromStatus, toStatus, userId);
        }
        else
        {
            _logger.LogWarning("Failed to move task {TaskId} from {FromStatus} to {ToStatus} by user {UserId}",
                taskId, fromStatus, toStatus, userId);
        }
    }

    public void LogConflictDetected(string userId, Guid taskId, ConflictType conflictType)
    {
        _logger.LogWarning("Conflict detected for task {TaskId} by user {UserId}. Type: {ConflictType}",
            taskId, userId, conflictType);
    }

    public void LogRollback(string userId, Guid taskId, string reason)
    {
        _logger.LogInformation("Rolling back task {TaskId} for user {UserId}. Reason: {Reason}",
            taskId, userId, reason);
    }
}
```

## Performance Considerations

### 1. Message Throttling

```csharp
public class MessageThrottler
{
    private readonly Dictionary<string, DateTime> _lastSent = new();
    private readonly TimeSpan _throttleInterval = TimeSpan.FromMilliseconds(100);

    public bool ShouldThrottle(string key)
    {
        var now = DateTime.UtcNow;

        if (_lastSent.TryGetValue(key, out var lastSent))
        {
            if (now - lastSent < _throttleInterval)
            {
                return true;
            }
        }

        _lastSent[key] = now;
        return false;
    }
}
```

### 2. Connection Pool Management

```csharp
public class ConnectionManager
{
    private readonly ConcurrentDictionary<string, HashSet<string>> _boardConnections = new();
    private readonly ConcurrentDictionary<string, DateTime> _lastActivity = new();

    public void AddConnection(string boardId, string connectionId)
    {
        _boardConnections.AddOrUpdate(boardId,
            new HashSet<string> { connectionId },
            (key, existing) => { existing.Add(connectionId); return existing; });

        _lastActivity[connectionId] = DateTime.UtcNow;
    }

    public void RemoveConnection(string boardId, string connectionId)
    {
        if (_boardConnections.TryGetValue(boardId, out var connections))
        {
            connections.Remove(connectionId);
        }
        _lastActivity.TryRemove(connectionId, out _);
    }

    public async Task CleanupInactiveConnections(TimeSpan maxIdleTime)
    {
        var now = DateTime.UtcNow;
        var inactiveConnections = _lastActivity
            .Where(kvp => now - kvp.Value > maxIdleTime)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var connectionId in inactiveConnections)
        {
            // Find and remove from all boards
            foreach (var kvp in _boardConnections)
            {
                kvp.Value.Remove(connectionId);
            }
            _lastActivity.TryRemove(connectionId, out _);
        }
    }
}
```

This comprehensive guide provides the exact patterns needed for implementing concurrent task updates in Blazor Server applications, with specific focus on race condition prevention, optimistic updates with rollback, and real-time synchronization using SignalR.