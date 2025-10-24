# SignalR Hub Contracts: Taskify Real-time Communication

**Date**: 2025-10-24
**Purpose**: Define real-time communication contracts for collaborative Kanban features

## KanbanHub SignalR Contract

### Hub Methods (Client to Server)

#### Join Project Board
```csharp
// Client joins a project's Kanban board to receive real-time updates
Task JoinProjectAsync(string projectId)
```

#### Leave Project Board
```csharp
// Client leaves a project's Kanban board
Task LeaveProjectAsync(string projectId)
```

#### Task Moved
```csharp
// Notify server that a task was moved to a different column
Task<TaskMoveResult> TaskMovedAsync(TaskMoveRequest request)
```

#### Task Updated
```csharp
// Notify server that task properties were updated
Task<TaskUpdateResult> TaskUpdatedAsync(TaskUpdateRequest request)
```

#### Comment Added
```csharp
// Notify server that a comment was added
Task<CommentResult> CommentAddedAsync(CommentAddRequest request)
```

#### Comment Updated
```csharp
// Notify server that a comment was updated
Task<CommentResult> CommentUpdatedAsync(CommentUpdateRequest request)
```

### Server-to-Client Events

#### Task Moved Event
```csharp
// Broadcast to all clients in the project when a task is moved
public event Func<TaskMovedEvent, Task>? OnTaskMoved;

// Event payload
public class TaskMovedEvent
{
    public string TaskId { get; set; }
    public string ProjectId { get; set; }
    public TaskStatus OldStatus { get; set; }
    public TaskStatus NewStatus { get; set; }
    public int OldOrder { get; set; }
    public int NewOrder { get; set; }
    public User MovedBy { get; set; }
    public DateTime Timestamp { get; set; }
}
```

#### Task Updated Event
```csharp
// Broadcast to all clients in the project when a task is updated
public event Func<TaskUpdatedEvent, Task>? OnTaskUpdated;

// Event payload
public class TaskUpdatedEvent
{
    public string TaskId { get; set; }
    public string ProjectId { get; set; }
    public TaskUpdateData Changes { get; set; }
    public User UpdatedBy { get; set; }
    public DateTime Timestamp { get; set; }
}

public class TaskUpdateData
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? AssignedUserId { get; set; }
    public User? AssignedUser { get; set; }
}
```

#### Comment Added Event
```csharp
// Broadcast to all clients in the project when a comment is added
public event Func<CommentAddedEvent, Task>? OnCommentAdded;

// Event payload
public class CommentAddedEvent
{
    public string CommentId { get; set; }
    public string TaskId { get; set; }
    public string ProjectId { get; set; }
    public string Content { get; set; }
    public User Author { get; set; }
    public DateTime Timestamp { get; set; }
}
```

#### Comment Updated Event
```csharp
// Broadcast to all clients in the project when a comment is updated
public event Func<CommentUpdatedEvent, Task>? OnCommentUpdated;

// Event payload
public class CommentUpdatedEvent
{
    public string CommentId { get; set; }
    public string TaskId { get; set; }
    public string ProjectId { get; set; }
    public string Content { get; set; }
    public User Author { get; set; }
    public User EditedBy { get; set; }
    public DateTime Timestamp { get; set; }
    public bool IsEdited { get; set; }
}
```

#### User Joined Project Event
```csharp
// Notify other users when someone joins the project
public event Func<UserJoinedProjectEvent, Task>? OnUserJoinedProject;

// Event payload
public class UserJoinedProjectEvent
{
    public string ProjectId { get; set; }
    public User User { get; set; }
    public DateTime Timestamp { get; set; }
}
```

#### User Left Project Event
```csharp
// Notify other users when someone leaves the project
public event Func<UserLeftProjectEvent, Task>? OnUserLeftProject;

// Event payload
public class UserLeftProjectEvent
{
    public string ProjectId { get; set; }
    public User User { get; set; }
    public DateTime Timestamp { get; set; }
}
```

## Request/Response DTOs

### Task Move Request
```csharp
public class TaskMoveRequest
{
    public string TaskId { get; set; }
    public string ProjectId { get; set; }
    public TaskStatus NewStatus { get; set; }
    public int NewOrder { get; set; }
    public string UserId { get; set; }
}

public class TaskMoveResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public Task? UpdatedTask { get; set; }
}
```

### Task Update Request
```csharp
public class TaskUpdateRequest
{
    public string TaskId { get; set; }
    public string ProjectId { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? AssignedUserId { get; set; }
    public string UserId { get; set; }
}

public class TaskUpdateResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public Task? UpdatedTask { get; set; }
}
```

### Comment Request/Response
```csharp
public class CommentAddRequest
{
    public string TaskId { get; set; }
    public string ProjectId { get; set; }
    public string Content { get; set; }
    public string UserId { get; set; }
}

public class CommentUpdateRequest
{
    public string CommentId { get; set; }
    public string TaskId { get; set; }
    public string ProjectId { get; set; }
    public string Content { get; set; }
    public string UserId { get; set; }
}

public class CommentResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public Comment? Comment { get; set; }
}
```

## Client-Side Integration

### JavaScript/TypeScript Client
```typescript
// Hub connection setup
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/kanbanHub")
    .withAutomaticReconnect()
    .build();

// Join project board
async function joinProject(projectId: string) {
    await connection.invoke("JoinProjectAsync", projectId);
}

// Leave project board
async function leaveProject(projectId: string) {
    await connection.invoke("LeaveProjectAsync", projectId);
}

// Move task
async function moveTask(taskId: string, projectId: string, newStatus: TaskStatus, newOrder: number) {
    const request = {
        taskId,
        projectId,
        newStatus,
        newOrder,
        userId: getCurrentUserId()
    };
    return await connection.invoke("TaskMovedAsync", request);
}

// Event handlers
connection.on("TaskMoved", (event: TaskMovedEvent) => {
    handleTaskMoved(event);
});

connection.on("TaskUpdated", (event: TaskUpdatedEvent) => {
    handleTaskUpdated(event);
});

connection.on("CommentAdded", (event: CommentAddedEvent) => {
    handleCommentAdded(event);
});

connection.on("CommentUpdated", (event: CommentUpdatedEvent) => {
    handleCommentUpdated(event);
});

connection.on("UserJoinedProject", (event: UserJoinedProjectEvent) => {
    handleUserJoined(event);
});

connection.on("UserLeftProject", (event: UserLeftProjectEvent) => {
    handleUserLeft(event);
});
```

### C# Blazor Client
```csharp
// Hub connection service
public class KanbanHubService
{
    private readonly HubConnection _hubConnection;

    public KanbanHubService(NavigationManager navigationManager)
    {
        _hubConnection = new HubConnectionBuilder()
            .WithUrl(navigationManager.ToAbsoluteUri("/kanbanHub"))
            .WithAutomaticReconnect()
            .Build();

        SetupEventHandlers();
    }

    public async Task JoinProjectAsync(string projectId)
    {
        await _hubConnection.SendAsync("JoinProjectAsync", projectId);
    }

    public async Task LeaveProjectAsync(string projectId)
    {
        await _hubConnection.SendAsync("LeaveProjectAsync", projectId);
    }

    public async Task<TaskMoveResult> MoveTaskAsync(TaskMoveRequest request)
    {
        return await _hubConnection.InvokeAsync<TaskMoveResult>("TaskMovedAsync", request);
    }

    // Event setup
    private void SetupEventHandlers()
    {
        _hubConnection.On<TaskMovedEvent>("TaskMoved", HandleTaskMoved);
        _hubConnection.On<TaskUpdatedEvent>("TaskUpdated", HandleTaskUpdated);
        _hubConnection.On<CommentAddedEvent>("CommentAdded", HandleCommentAdded);
        _hubConnection.On<CommentUpdatedEvent>("CommentUpdated", HandleCommentUpdated);
        _hubConnection.On<UserJoinedProjectEvent>("UserJoinedProject", HandleUserJoined);
        _hubConnection.On<UserLeftProjectEvent>("UserLeftProject", HandleUserLeft);
    }

    // Event handlers would update the UI
    private void HandleTaskMoved(TaskMovedEvent eventData)
    {
        // Update UI with new task position
        // Notify component to re-render
    }
}
```

## Performance Considerations

### Message Throttling
```csharp
// Implement throttling for rapid task movements
public class ThrottledTaskMovement
{
    private readonly Timer _throttleTimer;
    private readonly ConcurrentQueue<TaskMoveRequest> _pendingMoves;
    private readonly SemaphoreSlim _semaphore;

    public async Task QueueTaskMove(TaskMoveRequest request)
    {
        _pendingMoves.Enqueue(request);
        _throttleTimer.Change(TimeSpan.FromMilliseconds(100), Timeout.InfiniteTimeSpan);
    }

    private async Task ProcessPendingMoves()
    {
        await _semaphore.WaitAsync();
        try
        {
            while (_pendingMoves.TryDequeue(out var request))
            {
                await ProcessTaskMove(request);
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
```

### Connection Management
```csharp
// Handle connection lifecycle properly
public class ConnectionManager
{
    private readonly ConcurrentDictionary<string, HashSet<string>> _projectConnections;

    public async Task HandleUserDisconnection(string connectionId)
    {
        // Clean up user from all projects
        foreach (var projectId in GetUserProjects(connectionId))
        {
            await RemoveUserFromProject(connectionId, projectId);
            await NotifyUserLeftProject(connectionId, projectId);
        }
    }
}
```

### Error Handling
```csharp
// Robust error handling for real-time operations
public async Task<TaskMoveResult> TaskMovedAsync(TaskMoveRequest request)
{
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
        var result = await _taskService.MoveTaskAsync(request);

        if (result.Success)
        {
            // Broadcast to other users
            await Clients.OthersInGroup(request.ProjectId)
                .SendAsync("TaskMoved", CreateTaskMovedEvent(request, result.Task));
        }

        return result;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error moving task {TaskId}", request.TaskId);
        return new TaskMoveResult
        {
            Success = false,
            ErrorMessage = "Failed to move task"
        };
    }
}
```

## Security Considerations

### Authorization
```csharp
// Ensure users can only join projects they have access to
[Authorize]
public async Task JoinProjectAsync(string projectId)
{
    var userId = Context.UserIdentifier;
    if (!await _projectService.CanUserAccessProject(userId, projectId))
    {
        throw new HubException("Access denied to project");
    }

    await Groups.AddToGroupAsync(Context.ConnectionId, projectId);

    await Clients.OthersInGroup(projectId)
        .SendAsync("UserJoinedProject", new UserJoinedProjectEvent
        {
            ProjectId = projectId,
            User = await _userService.GetUserById(userId),
            Timestamp = DateTime.UtcNow
        });
}
```

### Input Validation
```csharp
// Validate all inputs to prevent attacks
public class TaskMoveRequestValidator : AbstractValidator<TaskMoveRequest>
{
    public TaskMoveRequestValidator()
    {
        RuleFor(x => x.TaskId).NotEmpty();
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.NewStatus).IsInEnum();
        RuleFor(x => x.NewOrder).GreaterThanOrEqualTo(0);
        RuleFor(x => x.UserId).NotEmpty();
    }
}
```