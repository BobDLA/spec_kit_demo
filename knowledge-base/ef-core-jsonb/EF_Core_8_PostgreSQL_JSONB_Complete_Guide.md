# EF Core 8.0 PostgreSQL JSONB Configuration Complete Guide

## Overview

EF Core 8.0 introduces comprehensive support for PostgreSQL JSONB columns through the `ToJson()` method. This guide provides precise configuration examples for mapping complex C# types to JSONB columns.

## 1. DbContext OnModelCreating Configuration

### Basic Task Entity with TaskMetadata Complex Type

```csharp
// Complex type definition
[ComplexType]
public class TaskMetadata
{
    public string Priority { get; set; } = "Medium";
    public List<string> Tags { get; set; } = new();
    public Dictionary<string, object> CustomFields { get; set; } = new();
    public DateTime? DueDate { get; set; }
    public TimeSpan? EstimatedDuration { get; set; }
    public TaskStatus Status { get; set; }
}

public enum TaskStatus
{
    NotStarted,
    InProgress,
    Completed,
    Blocked
}

// Main entity
public class Task
{
    public int Id { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public TaskMetadata Metadata { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

// DbContext configuration
public class TaskDbContext : DbContext
{
    public DbSet<Task> Tasks { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseNpgsql("Host=localhost;Database=TaskDB;Username=postgres;Password=password");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configure TaskMetadata as JSONB column
        modelBuilder.Entity<Task>()
            .ComplexProperty(t => t.Metadata, b =>
            {
                b.ToJson(); // This tells EF Core to map as JSONB
                // Optional: Configure specific column type
                b.Property(m => m.Priority).HasDefaultValue("Medium");
            });

        // Alternative configuration for more control
        modelBuilder.Entity<Task>()
            .Property(t => t.Metadata)
            .HasColumnType("jsonb");

        // Configure table
        modelBuilder.Entity<Task>()
            .ToTable("Tasks")
            .HasKey(t => t.Id);

        // Configure indexes
        modelBuilder.Entity<Task>()
            .HasIndex(t => t.CreatedAt);

        // Configure JSONB property index (requires PostgreSQL GIN index)
        modelBuilder.Entity<Task>()
            .HasIndex("Metadata")
            .HasMethod("gin")
            .HasOperators("jsonb_path_ops");
    }
}
```

### Advanced Configuration with Multiple Complex Types

```csharp
[ComplexType]
public class TaskAssignment
{
    public string AssignedTo { get; set; }
    public DateTime AssignedAt { get; set; }
    public string AssignedBy { get; set; }
}

[ComplexType]
public class TaskProgress
{
    public int PercentageComplete { get; set; }
    public List<TaskMilestone> Milestones { get; set; } = new();
    public string CurrentStage { get; set; }
}

[ComplexType]
public class TaskMilestone
{
    public string Name { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool IsRequired { get; set; }
}

public class EnhancedTask
{
    public int Id { get; set; }
    public string Title { get; set; }
    public TaskMetadata Metadata { get; set; }
    public TaskAssignment Assignment { get; set; }
    public TaskProgress Progress { get; set; }
    public List<string> Dependencies { get; set; } = new();
}

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<EnhancedTask>()
        .ComplexProperty(t => t.Metadata, b => b.ToJson());

    modelBuilder.Entity<EnhancedTask>()
        .ComplexProperty(t => t.Assignment, b => b.ToJson());

    modelBuilder.Entity<EnhancedTask>()
        .ComplexProperty(t => t.Progress, b => b.ToJson());

    // Configure simple collections as JSONB
    modelBuilder.Entity<EnhancedTask>()
        .Property(t => t.Dependencies)
        .HasColumnType("jsonb");
}
```

## 2. Mapping Complex Objects Without ValueConverters

### Using Data Annotations

```csharp
public class Task
{
    public int Id { get; set; }
    public string Title { get; set; }

    [Column(TypeName = "jsonb")]
    [ComplexType]
    public TaskMetadata Metadata { get; set; }

    [Column(TypeName = "jsonb")]
    public List<string> Tags { get; set; } = new();

    [Column(TypeName = "jsonb")]
    public Dictionary<string, object> Properties { get; set; } = new();
}
```

### Fluent API Configuration

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // Complex type mapping
    modelBuilder.Entity<Task>()
        .ComplexProperty(t => t.Metadata)
        .ToJson();

    // Collection mapping
    modelBuilder.Entity<Task>()
        .Property(t => t.Tags)
        .HasColumnType("jsonb");

    // Dictionary mapping
    modelBuilder.Entity<Task>()
        .Property(t => t.Properties)
        .HasColumnType("jsonb");

    // Nested complex types
    modelBuilder.Entity<Task>()
        .ComplexProperty(t => t.Metadata, b =>
        {
            b.ToJson();
            b.Property(m => m.Tags).HasColumnType("jsonb");
            b.Property(m => m.CustomFields).HasColumnType("jsonb");
        });
}
```

## 3. LINQ Query Patterns for JSONB Properties

### Basic Property Queries

```csharp
// Query by metadata properties
var highPriorityTasks = await context.Tasks
    .Where(t => t.Metadata.Priority == "High")
    .ToListAsync();

// Query by nested properties
var overdueTasks = await context.Tasks
    .Where(t => t.Metadata.DueDate < DateTime.Now)
    .ToListAsync();

// Query by array contains
var taggedTasks = await context.Tasks
    .Where(t => t.Metadata.Tags.Contains("urgent"))
    .ToListAsync();

// Query by enum values
var inProgressTasks = await context.Tasks
    .Where(t => t.Metadata.Status == TaskStatus.InProgress)
    .ToListAsync();
```

### Advanced JSONB Queries

```csharp
// Query JSONB with PostgreSQL specific operators
var tasksByCustomField = await context.Tasks
    .Where(t => EF.Functions.JsonContains(t.Metadata.CustomFields, "\"difficulty\": \"hard\""))
    .ToListAsync();

// Query by JSON path expressions
var tasksWithSpecificTag = await context.Tasks
    .Where(t => EF.Functions.JsonExtract<string>(t.Metadata, "$.Tags[0]") == "critical")
    .ToListAsync();

// Query array length
var tasksWithMultipleTags = await context.Tasks
    .Where(t => EF.Functions.JsonArrayLength(t.Metadata.Tags) > 3)
    .ToListAsync();

// Query by existence of key
var tasksWithDueDate = await context.Tasks
    .Where(t => EF.Functions.JsonExists(t.Metadata, "DueDate"))
    .ToListAsync();
```

### Projection and Transformation

```csharp
// Project specific JSONB properties
var taskSummaries = await context.Tasks
    .Select(t => new
    {
        t.Title,
        Priority = t.Metadata.Priority,
        Status = t.Metadata.Status,
        TagCount = t.Metadata.Tags.Count,
        HasDueDate = t.Metadata.DueDate.HasValue
    })
    .ToListAsync();

// Query and transform JSONB data
var taskDetails = await context.Tasks
    .Where(t => t.Metadata.Status == TaskStatus.InProgress)
    .Select(t => new
    {
        t.Title,
        Metadata = new
        {
            Priority = t.Metadata.Priority,
            Tags = t.Metadata.Tags.Take(5).ToList(),
            DueDate = t.Metadata.DueDate,
            EstimatedHours = t.Metadata.EstimatedDuration?.TotalHours
        }
    })
    .ToListAsync();
```

## 4. JSONB Index Configuration

### Basic GIN Index

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Task>()
        .HasIndex("Metadata")
        .HasMethod("gin")
        .HasName("ix_tasks_metadata_gin");

    // Default GIN index for general JSONB queries
    modelBuilder.Entity<Task>()
        .HasIndex(t => t.Metadata)
        .HasMethod("gin")
        .HasOperators("jsonb_ops");
}
```

### Path-specific GIN Index

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // Index for specific JSON paths
    modelBuilder.Entity<Task>()
        .HasIndex("Metadata")
        .HasMethod("gin")
        .HasOperators("jsonb_path_ops")
        .HasName("ix_tasks_metadata_path");

    // Expression index for specific properties
    modelBuilder.Entity<Task>()
        .HasIndex("Metadata->>'Priority'")
        .HasName("ix_tasks_metadata_priority");

    modelBuilder.Entity<Task>()
        .HasIndex("Metadata->>'Status'")
        .HasName("ix_tasks_metadata_status");
}
```

### Advanced Index Configuration

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // Composite index including JSONB property
    modelBuilder.Entity<Task>()
        .HasIndex(new[] { "CreatedAt", "Metadata->>'Priority'" })
        .HasName("ix_tasks_created_priority");

    // Partial index on JSONB property
    modelBuilder.Entity<Task>()
        .HasIndex("Metadata->>'Status'")
        .HasFilter("Metadata->>'Status' = 'InProgress'")
        .HasName("ix_tasks_inprogress");

    // Index on array elements
    modelBuilder.Entity<Task>()
        .HasIndex("Metadata->'Tags'")
        .HasMethod("gin")
        .HasName("ix_tasks_metadata_tags");
}
```

## 5. Migration Examples

### Initial Migration

```csharp
public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Tasks",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Title = table.Column<string>(type: "text", nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                Metadata = table.Column<TaskMetadata>(type: "jsonb", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tasks", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Tasks_CreatedAt",
            table: "Tasks",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "ix_tasks_metadata_gin",
            table: "Tasks",
            column: "Metadata",
            method: "gin");

        migrationBuilder.CreateIndex(
            name: "ix_tasks_metadata_priority",
            table: "Tasks",
            column: "Metadata->>'Priority'");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Tasks");
    }
}
```

### Adding JSONB Column to Existing Table

```csharp
public partial class AddMetadataToTasks : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<TaskMetadata>(
            name: "Metadata",
            table: "Tasks",
            type: "jsonb",
            nullable: false,
            defaultValue: new TaskMetadata { Priority = "Medium", Status = TaskStatus.NotStarted });

        migrationBuilder.CreateIndex(
            name: "IX_Tasks_Metadata_Priority",
            table: "Tasks",
            column: "Metadata->>'Priority'");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Tasks_Metadata_Priority",
            table: "Tasks");

        migrationBuilder.DropColumn(
            name: "Metadata",
            table: "Tasks");
    }
}
```

### Migration for Enhanced JSONB Indexing

```csharp
public partial class AddEnhancedJsonbIndexes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "ix_tasks_metadata_path_ops",
            table: "Tasks",
            column: "Metadata",
            method: "gin",
            operators: new[] { "jsonb_path_ops" });

        migrationBuilder.CreateIndex(
            name: "ix_tasks_metadata_status",
            table: "Tasks",
            column: "Metadata->>'Status'");

        migrationBuilder.CreateIndex(
            name: "ix_tasks_created_priority",
            table: "Tasks",
            columns: new[] { "CreatedAt", "Metadata->>'Priority'" });

        // SQL for creating a partial index
        migrationBuilder.Sql(
            @"CREATE INDEX ix_tasks_inprogress
              ON tasks USING gin (Metadata->>'Status')
              WHERE Metadata->>'Status' = 'InProgress'");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP INDEX ix_tasks_inprogress");

        migrationBuilder.DropIndex(
            name: "ix_tasks_created_priority",
            table: "Tasks");

        migrationBuilder.DropIndex(
            name: "ix_tasks_metadata_status",
            table: "Tasks");

        migrationBuilder.DropIndex(
            name: "ix_tasks_metadata_path_ops",
            table: "Tasks");
    }
}
```

## 6. Performance Optimization Tips

### Query Optimization

```csharp
// Use specific JSON path queries for better performance
var optimizedQuery = await context.Tasks
    .Where(t => EF.Functions.JsonExtract<string>(t.Metadata, "$.Priority") == "High")
    .Where(t => t.Metadata.Status == TaskStatus.InProgress)
    .OrderBy(t => EF.Functions.JsonExtract<DateTime>(t.Metadata, "$.DueDate"))
    .Take(50)
    .ToListAsync();

// Use compiled queries for frequently executed JSONB queries
private static readonly Func<TaskDbContext, string, Task<List<Task>>> GetTasksByPriorityCompiled =
    EF.CompileAsyncQuery((TaskDbContext context, string priority) =>
        context.Tasks.Where(t => t.Metadata.Priority == priority).ToList());

var result = await GetTasksByPriorityCompiled(context, "High");
```

### Index Usage Verification

```sql
-- Check if JSONB indexes are being used
EXPLAIN ANALYZE
SELECT * FROM tasks
WHERE Metadata->>'Priority' = 'High'
AND Metadata->>'Status' = 'InProgress';

-- Check index statistics
SELECT
    schemaname,
    tablename,
    indexname,
    idx_scan,
    idx_tup_read,
    idx_tup_fetch
FROM pg_stat_user_indexes
WHERE tablename = 'tasks';
```

## 7. Best Practices

1. **Always use ToJson() for complex types** - This is the recommended approach in EF Core 8.0
2. **Create appropriate GIN indexes** - Essential for good JSONB query performance
3. **Use specific JSON path expressions** - More efficient than full document scans
4. **Consider JSONB vs JSON** - Use JSONB for better performance and indexing capabilities
5. **Test query performance** - Use EXPLAIN ANALYZE to verify index usage
6. **Schema validation** - Implement client-side validation for JSONB data structure
7. **Migration strategy** - Plan for data migration when changing JSONB structure

## 8. Common Pitfalls to Avoid

1. **Don't mix ToJson() with ValueConverters** - They serve the same purpose
2. **Avoid storing huge documents** - JSONB has size limitations
3. **Don't forget to configure indexes** - Unindexed JSONB queries can be slow
4. **Be careful with null handling** - JSONB columns can be null or contain null values
5. **Watch serialization behavior** - Some types may not serialize as expected