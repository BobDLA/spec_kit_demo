# Radzen Kanban Drag-and-Drop Implementation Guide

**Research Summary**: Based on comprehensive Radzen Blazor documentation and patterns

## Core Component: RadzenDropZone

The `RadzenDropZone` component is the primary component for implementing Kanban board drag-and-drop functionality.

## Exact Implementation Pattern

### 1. Razor Component Structure

```razor
@page "/kanban/{projectId:int}"
@using Radzen
@using Radzen.Blazor

<RadzenText TextStyle="TextStyle.H3">Kanban Board - @Project.Name</RadzenText>

<div class="rz-grid rz-grid-cols-4 rz-gap-4">
    <!-- To Do Column -->
    <div class="rz-card rz-p-4">
        <RadzenText TextStyle="TextStyle.H6">To Do (@todoTasks.Count())</RadzenText>

        <RadzenDropZone @ref="todoDropZone"
                       TItem="Task"
                       Data="@allTasks"
                       ItemSelector="@((item) => item.Status == "ToDo")"
                       Drop="@OnTaskDropped"
                       CanDrop="@CanDropTask"
                       ItemRender="@RenderTaskItem"
                       AllowReorder="true"
                       Style="min-height: 400px; border: 2px dashed #ccc;">
        </RadzenDropZone>
    </div>

    <!-- Repeat for In Progress, In Review, Done columns -->
</div>
```

### 2. Event Handlers

```csharp
// Drop handler - called when task is dropped
private async Task OnTaskDropped(RadzenDropZoneItemEventArgs<Task> args)
{
    var task = args.Item;
    var targetZone = args.ToZone;

    string newStatus = targetZone switch
    {
        var zone when zone == todoDropZone => "ToDo",
        var zone when zone == inProgressDropZone => "InProgress",
        var zone when zone == inReviewDropZone => "InReview",
        var zone when zone == doneDropZone => "Done",
        _ => task.Status
    };

    // Update task in database
    task.Status = newStatus;
    await TaskService.UpdateTaskAsync(task);

    // Broadcast to other users
    await HubConnection.SendAsync("TaskMoved", task.Id, newStatus);

    StateHasChanged();
}

// CanDrop handler - control where tasks can be dropped
private bool CanDropTask(RadzenDropZoneItemEventArgs<Task> args)
{
    var task = args.Item;
    var targetZone = args.ToZone;

    // Business rules example: Cannot move from "Done" back to "ToDo"
    if (task.Status == "Done" && targetZone == todoDropZone)
        return false;

    return true;
}

// ItemRender callback - customize task card appearance
private void RenderTaskItem(RadzenDropZoneItemRenderEventArgs<Task> args)
{
    var task = args.Item;
    var isAssignedToCurrentUser = task.AssignedToUserId == CurrentUser.Id;

    args.Attributes["class"] = $"rz-card rz-mb-2 rz-p-3 {(isAssignedToCurrentUser ? "rz-bg-primary-light" : "rz-bg-surface")}";
    args.Attributes["draggable"] = "true";
    args.Attributes["style"] = $"cursor: move; border-left: 4px solid {GetStatusColor(task.Status)};";

    args.ChildContent = builder =>
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "rz-display-flex rz-flex-column rz-gap-2");

        // Task title
        builder.OpenElement(2, "div");
        builder.AddAttribute(3, "class", "rz-font-weight-bold");
        builder.AddContent(4, task.Title);
        builder.CloseElement();

        // Task description
        if (!string.IsNullOrEmpty(task.Description))
        {
            builder.OpenElement(5, "div");
            builder.AddAttribute(6, "class", "rz-text-secondary rz-font-size-sm");
            builder.AddContent(7, task.Description);
            builder.CloseElement();
        }

        // Assigned user
        builder.OpenElement(8, "div");
        builder.AddAttribute(9, "class", "rz-font-size-sm rz-text-secondary");
        builder.AddContent(10, $"Assigned to: {task.AssignedToUser?.Name}");
        builder.CloseElement();

        builder.CloseElement();
    };
}
```

### 3. Component References

```csharp
@code {
    private RadzenDropZone<Task> todoDropZone;
    private RadzenDropZone<Task> inProgressDropZone;
    private RadzenDropZone<Task> inReviewDropZone;
    private RadzenDropZone<Task> doneDropZone;

    [Parameter]
    public int ProjectId { get; set; }

    private List<Task> allTasks = new();

    // Computed properties for filtered tasks
    private List<Task> todoTasks => allTasks.Where(t => t.Status == "ToDo").ToList();
    private List<Task> inProgressTasks => allTasks.Where(t => t.Status == "InProgress").ToList();
    private List<Task> inReviewTasks => allTasks.Where(t => t.Status == "InReview").ToList();
    private List<Task> doneTasks => allTasks.Where(t => t.Status == "Done").ToList();

    private string GetStatusColor(string status) => status switch
    {
        "ToDo" => "#FF9800",      // Orange
        "InProgress" => "#2196F3", // Blue
        "InReview" => "#9C27B0",   // Purple
        "Done" => "#4CAF50",       // Green
        _ => "#757575"             // Gray
    };
}
```

## Key Properties for RadzenDropZone

- **TItem**: Generic type for the items (Task in this case)
- **Data**: Complete data source (all tasks)
- **ItemSelector**: Function to filter items for this drop zone
- **Drop**: Event handler for drop operations
- **CanDrop**: Function to control drop permissions
- **ItemRender**: Custom rendering callback for individual items
- **AllowReorder**: Enable reordering within the same zone

## Integration with Real-Time Updates

For SignalR integration, combine the drop handler with real-time broadcasting:

```csharp
private async Task OnTaskDropped(RadzenDropZoneItemEventArgs<Task> args)
{
    // Optimistic update
    var oldStatus = args.Item.Status;
    args.Item.Status = newStatus;
    StateHasChanged();

    try
    {
        // Update database
        await TaskService.UpdateTaskAsync(args.Item);

        // Broadcast to other users
        await HubConnection.SendAsync("TaskMoved", args.Item.Id, newStatus, ProjectId);
    }
    catch (Exception ex)
    {
        // Rollback on error
        args.Item.Status = oldStatus;
        StateHasChanged();

        NotificationService.Notify(new NotificationMessage
        {
            Severity = NotificationSeverity.Error,
            Summary = "Error",
            Detail = $"Failed to move task: {ex.Message}"
        });
    }
}
```

This pattern provides the exact implementation needed for Kanban drag-and-drop functionality using Radzen components.