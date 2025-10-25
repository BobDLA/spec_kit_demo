using Microsoft.EntityFrameworkCore;
using TaskManagementExample;
using TaskManagementExample.Migrations;

// Complete working example demonstrating EF Core 8.0 JSONB usage
public class Program
{
    public static async Task Main(string[] args)
    {
        // Configure DbContext
        var options = new DbContextOptionsBuilder<TaskDbContext>()
            .UseNpgsql("Host=localhost;Database=TaskManagementDB;Username=postgres;Password=password;Port=5432")
            .LogTo(Console.WriteLine, Microsoft.Extensions.Logging.LogLevel.Information)
            .EnableSensitiveDataLogging()
            .Options;

        using var context = new TaskDbContext(options);

        // Ensure database is created
        await context.Database.EnsureCreatedAsync();

        // Demonstrate JSONB operations
        await DemonstrateJsonbOperations(context);

        Console.WriteLine("JSONB operations completed successfully!");
    }

    private static async Task DemonstrateJsonbOperations(TaskDbContext context)
    {
        var repository = new TaskRepository(context);
        var service = new TaskService(context);

        // 1. Create sample tasks with complex JSONB data
        await CreateSampleTasks(service);

        // 2. Query by JSONB properties
        await QueryByJsonbProperties(repository);

        // 3. Update JSONB properties
        await UpdateJsonbProperties(service);

        // 4. Advanced JSONB queries
        await PerformAdvancedJsonbQueries(repository);

        // 5. Performance demonstrations
        await DemonstratePerformanceOptimizations(repository);
    }

    private static async Task CreateSampleTasks(TaskService service)
    {
        Console.WriteLine("\n=== Creating Sample Tasks ===");

        var tasks = new List<Task>
        {
            new Task
            {
                Title = "Implement User Authentication",
                Description = "Add JWT-based authentication to the application",
                CreatedBy = "john.doe",
                Metadata = new TaskMetadata
                {
                    Priority = "High",
                    Status = TaskStatus.InProgress,
                    Category = "Security",
                    Complexity = 8,
                    DueDate = DateTime.UtcNow.AddDays(7),
                    EstimatedDuration = TimeSpan.FromHours(16),
                    Tags = new List<string> { "security", "authentication", "jwt", "backend" },
                    CustomFields = new Dictionary<string, object>
                    {
                        ["sprint"] = "Sprint 3",
                        ["epic"] = "User Management",
                        ["story_points"] = 8
                    }
                },
                Assignment = new TaskAssignment
                {
                    AssignedTo = "alice.smith",
                    AssignedBy = "john.doe",
                    AssignedAt = DateTime.UtcNow.AddDays(-2),
                    Reviewers = new List<string> { "bob.wilson", "carol.jones" }
                },
                Progress = new TaskProgress
                {
                    PercentageComplete = 65,
                    CurrentStage = "Implementation",
                    LastUpdated = DateTime.UtcNow.AddHours(-2),
                    Notes = "JWT library integrated, working on refresh token logic",
                    Milestones = new List<TaskMilestone>
                    {
                        new TaskMilestone { Name = "Research JWT libraries", CompletedAt = DateTime.UtcNow.AddDays(-5), IsRequired = true, Weight = 2 },
                        new TaskMilestone { Name = "Implement token generation", CompletedAt = DateTime.UtcNow.AddDays(-3), IsRequired = true, Weight = 3 },
                        new TaskMilestone { Name = "Add refresh token support", IsRequired = true, Weight = 3 },
                        new TaskMilestone { Name = "Write unit tests", IsRequired = false, Weight = 2 }
                    }
                },
                Dependencies = new List<string> { "User-Model-Task-ID-123" },
                ExtendedProperties = new Dictionary<string, object>
                {
                    ["risk_level"] = "Medium",
                    ["compliance_required"] = true,
                    ["estimated_cost"] = 1200
                }
            },
            new Task
            {
                Title = "Design Database Schema",
                Description = "Create efficient database schema for the application",
                CreatedBy = "alice.smith",
                Metadata = new TaskMetadata
                {
                    Priority = "Critical",
                    Status = TaskStatus.InReview,
                    Category = "Database",
                    Complexity = 6,
                    DueDate = DateTime.UtcNow.AddDays(3),
                    Tags = new List<string> { "database", "schema", "postgresql", "design" },
                    CustomFields = new Dictionary<string, object>
                    {
                        ["sprint"] = "Sprint 2",
                        ["epic"] = "Infrastructure",
                        ["story_points"] = 5
                    }
                },
                Assignment = new TaskAssignment
                {
                    AssignedTo = "bob.wilson",
                    AssignedBy = "alice.smith",
                    AssignedAt = DateTime.UtcNow.AddDays(-1),
                    Reviewers = new List<string> { "carol.jones" }
                },
                Progress = new TaskProgress
                {
                    PercentageComplete = 90,
                    CurrentStage = "Review",
                    LastUpdated = DateTime.UtcNow.AddMinutes(-30),
                    Notes = "Schema design complete, waiting for final review",
                    Milestones = new List<TaskMilestone>
                    {
                        new TaskMilestone { Name = "Analyze requirements", CompletedAt = DateTime.UtcNow.AddDays(-4), IsRequired = true, Weight = 2 },
                        new TaskMilestone { Name = "Design ERD", CompletedAt = DateTime.UtcNow.AddDays(-2), IsRequired = true, Weight = 3 },
                        new TaskMilestone { Name = "Create migration scripts", CompletedAt = DateTime.UtcNow.AddDays(-1), IsRequired = true, Weight = 3 },
                        new TaskMilestone { Name = "Performance optimization", IsRequired = false, Weight = 2 }
                    }
                },
                ExtendedProperties = new Dictionary<string, object>
                {
                    ["tables_count"] = 15,
                    ["estimated_storage"] = "50GB",
                    ["backup_strategy"] = "daily"
                }
            },
            new Task
            {
                Title = "Fix Critical Production Bug",
                Description = "Resolve authentication issue affecting users",
                CreatedBy = "devops.team",
                Metadata = new TaskMetadata
                {
                    Priority = "Critical",
                    Status = TaskStatus.Blocked,
                    Category = "Bug Fix",
                    Complexity = 4,
                    DueDate = DateTime.UtcNow.AddHours(6),
                    Tags = new List<string> { "critical", "production", "bug", "urgent" },
                    CustomFields = new Dictionary<string, object>
                    {
                        ["bug_id"] = "BUG-2024-001",
                        ["affected_users"] = 150,
                        ["severity"] = "Critical"
                    }
                },
                Assignment = new TaskAssignment
                {
                    AssignedTo = "carol.jones",
                    AssignedBy = "devops.team",
                    AssignedAt = DateTime.UtcNow.AddMinutes(-30),
                    Reviewers = new List<string> { "alice.smith", "john.doe" }
                },
                Progress = new TaskProgress
                {
                    PercentageComplete = 20,
                    CurrentStage = "Investigation",
                    LastUpdated = DateTime.UtcNow.AddMinutes(-15),
                    Notes = "Root cause identified, but need DB access to implement fix",
                    Milestones = new List<TaskMilestone>
                    {
                        new TaskMilestone { Name = "Identify root cause", CompletedAt = DateTime.UtcNow.AddMinutes(-20), IsRequired = true, Weight = 2 },
                        new TaskMilestone { Name = "Implement fix", IsRequired = true, Weight = 3 },
                        new TaskMilestone { Name = "Deploy to staging", IsRequired = true, Weight = 2 },
                        new TaskMilestone { Name = "Production deployment", IsRequired = true, Weight = 3 }
                    }
                },
                Dependencies = new List<string> { "Database-Access-Approval" },
                ExtendedProperties = new Dictionary<string, object>
                {
                    ["incident_number"] = "INC-2024-001",
                    ["escalation_level"] = "2",
                    ["customer_impact"] = "High"
                }
            }
        };

        foreach (var task in tasks)
        {
            await service.CreateTaskAsync(task);
            Console.WriteLine($"Created task: {task.Title}");
        }
    }

    private static async Task QueryByJsonbProperties(TaskRepository repository)
    {
        Console.WriteLine("\n=== Querying by JSONB Properties ===");

        // Query by priority
        var highPriorityTasks = await repository.GetTasksByPriorityAsync("High");
        Console.WriteLine($"High priority tasks: {highPriorityTasks.Count}");

        // Query by status
        var inProgressTasks = await repository.GetTasksByStatusAsync(TaskStatus.InProgress);
        Console.WriteLine($"In-progress tasks: {inProgressTasks.Count}");

        // Query by assignee
        var assignedTasks = await repository.GetTasksByAssigneeAsync("alice.smith");
        Console.WriteLine($"Tasks assigned to alice.smith: {assignedTasks.Count}");

        // Query by tag
        var securityTasks = await repository.GetTasksWithTagAsync("security");
        Console.WriteLine($"Security-related tasks: {securityTasks.Count}");

        // Query overdue tasks
        var overdueTasks = await repository.GetOverdueTasksAsync();
        Console.WriteLine($"Overdue tasks: {overdueTasks.Count}");

        // Query by category
        var dbTasks = await repository.GetTasksByCategoryAsync("Database");
        Console.WriteLine($"Database tasks: {dbTasks.Count}");
    }

    private static async Task UpdateJsonbProperties(TaskService service)
    {
        Console.WriteLine("\n=== Updating JSONB Properties ===");

        var tasks = await service._context.Tasks.ToListAsync();

        if (tasks.Any())
        {
            var task = tasks.First();

            // Update metadata
            task.Metadata.Status = TaskStatus.Completed;
            task.Metadata.PercentageComplete = 100;
            task.Metadata.Tags.Add("completed");
            task.Metadata.CustomFields["completed_at"] = DateTime.UtcNow;

            // Update progress
            task.Progress.PercentageComplete = 100;
            task.Progress.CurrentStage = "Completed";
            task.Progress.LastUpdated = DateTime.UtcNow;
            task.Progress.Notes = "Task completed successfully";

            // Complete remaining milestones
            foreach (var milestone in task.Progress.Milestones.Where(m => !m.CompletedAt.HasValue))
            {
                milestone.CompletedAt = DateTime.UtcNow;
            }

            await service.UpdateTaskAsync(task);
            Console.WriteLine($"Updated task: {task.Title}");
        }
    }

    private static async Task PerformAdvancedJsonbQueries(TaskRepository repository)
    {
        Console.WriteLine("\n=== Advanced JSONB Queries ===");

        // Query tasks with dependencies
        var tasksWithDeps = await repository.GetTasksWithDependenciesAsync();
        Console.WriteLine($"Tasks with dependencies: {tasksWithDeps.Count}");

        // Query by custom field
        var sprint3Tasks = await repository.SearchTasksByCustomFieldAsync("sprint", "Sprint 3");
        Console.WriteLine($"Sprint 3 tasks: {sprint3Tasks.Count}");

        // Get status counts
        var statusCounts = await repository.GetTaskStatusCountAsync();
        Console.WriteLine("Task status distribution:");
        foreach (var (status, count) in statusCounts)
        {
            Console.WriteLine($"  {status}: {count}");
        }

        // Query by progress range
        var inProgressTasks = await repository.GetTasksProgressInRangeAsync(25, 75);
        Console.WriteLine($"Tasks 25-75% complete: {inProgressTasks.Count}");
    }

    private static async Task DemonstratePerformanceOptimizations(TaskRepository repository)
    {
        Console.WriteLine("\n=== Performance Optimization Demonstrations ===");

        // Use compiled query for better performance
        var highPriorityTasks = await GetHighPriorityTasksCompiled(repository._context);
        Console.WriteLine($"High priority tasks (compiled query): {highPriorityTasks.Count}");

        // Demonstrate efficient JSONB queries with specific paths
        var efficientQuery = await repository._context.Tasks
            .Where(t => EF.Functions.JsonExtract<string>(t.Metadata, "$.Priority") == "High")
            .Where(t => EF.Functions.JsonExtract<string>(t.Metadata, "$.Category") == "Security")
            .Select(t => new
            {
                t.Title,
                Priority = t.Metadata.Priority,
                Assignee = t.Assignment.AssignedTo,
                Progress = t.Progress.PercentageComplete
            })
            .ToListAsync();

        Console.WriteLine($"Efficient JSONB query results: {efficientQuery.Count}");

        // Show index usage information
        var highComplexityTasks = await repository.GetHighComplexityTasksAsync(5);
        Console.WriteLine($"High complexity tasks (index usage): {highComplexityTasks.Count}");
    }

    // Compiled query for better performance
    private static readonly Func<TaskDbContext, string, Task<List<Task>>> GetHighPriorityTasksCompiled =
        EF.CompileAsyncQuery((TaskDbContext context, string priority) =>
            context.Tasks
                .Where(t => t.Metadata.Priority == priority)
                .Where(t => t.Metadata.Status != TaskStatus.Completed)
                .OrderBy(t => t.Metadata.DueDate)
                .Take(20)
                .ToList());
}