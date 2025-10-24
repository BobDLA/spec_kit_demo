# Data Model: Taskify Kanban Management System

**Date**: 2025-10-24
**Technology**: PostgreSQL with Entity Framework Core 8.0

## Entity Relationships Overview

```mermaid
erDiagram
    User ||--o{ Project : "creates/owns"
    User ||--o{ Task : "assigned to"
    User ||--o{ Comment : "creates"
    Project ||--o{ Task : "contains"
    Task ||--o{ Comment : "has"

    User {
        Guid Id PK
        string Name
        string Role
        string Email
        string AvatarUrl
        DateTime CreatedAt
        bool IsActive
    }

    Project {
        Guid Id PK
        string Title
        string Description
        Guid OwnerId FK
        DateTime CreatedAt
        DateTime UpdatedAt
        bool IsActive
    }

    Task {
        Guid Id PK
        string Title
        string Description
        TaskStatus Status
        Guid ProjectId FK
        Guid? AssignedUserId FK
        Guid CreatedByUserId FK
        DateTime CreatedAt
        DateTime UpdatedAt
        int Order
        json Metadata
    }

    Comment {
        Guid Id PK
        string Content
        Guid TaskId FK
        Guid AuthorUserId FK
        DateTime CreatedAt
        DateTime UpdatedAt
        bool IsEdited
        Guid? EditedByUserId FK
        DateTime? EditedAt
    }
```

## Core Entities

### User Entity

Represents team members with predefined roles (1 Product Manager, 4 Engineers).

```csharp
public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Role { get; set; } = string.Empty; // "Product Manager" or "Engineer"

    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? AvatarUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual ICollection<Project> OwnedProjects { get; set; } = new List<Project>();
    public virtual ICollection<Task> AssignedTasks { get; set; } = new List<Task>();
    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
```

### Project Entity

Represents work containers with title, description, and collection of tasks.

```csharp
public class Project
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Required]
    public Guid OwnerId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual User Owner { get; set; } = null!;
    public virtual ICollection<Task> Tasks { get; set; } = new List<Task>();
}
```

### Task Entity

Represents work items with title, description, current status, assignment, and comments.

```csharp
public class Task
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Required]
    public TaskStatus Status { get; set; } = TaskStatus.ToDo;

    [Required]
    public Guid ProjectId { get; set; }

    public Guid? AssignedUserId { get; set; }

    [Required]
    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public int Order { get; set; } = 0; // For ordering within columns

    [Column(TypeName = "jsonb")]
    public TaskMetadata Metadata { get; set; } = new TaskMetadata();

    // Navigation properties
    public virtual Project Project { get; set; } = null!;
    public virtual User? AssignedUser { get; set; }
    public virtual User CreatedByUser { get; set; } = null!;
    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
```

### Comment Entity

Represents user contributions to tasks with content, author, and edit history.

```csharp
public class Comment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(500)]
    public string Content { get; set; } = string.Empty;

    [Required]
    public Guid TaskId { get; set; }

    [Required]
    public Guid AuthorUserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public bool IsEdited { get; set; } = false;

    public Guid? EditedByUserId { get; set; }
    public DateTime? EditedAt { get; set; }

    // Navigation properties
    public virtual Task Task { get; set; } = null!;
    public virtual User AuthorUser { get; set; } = null!;
    public virtual User? EditedByUser { get; set; }
}
```

## Enums and Value Objects

### TaskStatus Enum

```csharp
public enum TaskStatus
{
    ToDo = 1,        // "To Do"
    InProgress = 2,  // "In Progress"
    InReview = 3,    // "In Review"
    Done = 4         // "Done"
}
```

### TaskMetadata Value Object

```csharp
public class TaskMetadata
{
    public Dictionary<string, object> CustomFields { get; set; } = new();
    public List<string> Tags { get; set; } = new();
    public int EstimatedHours { get; set; }
    public int ActualHours { get; set; }
    public DateTime? DueDate { get; set; }
    public string Priority { get; set; } = "Medium"; // Low, Medium, High, Critical
}
```

## Database Schema

### PostgreSQL Tables

```sql
-- Users table
CREATE TABLE users (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name VARCHAR(100) NOT NULL,
    role VARCHAR(50) NOT NULL,
    email VARCHAR(255) NOT NULL UNIQUE,
    avatar_url VARCHAR(500),
    created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    is_active BOOLEAN DEFAULT true
);

-- Projects table
CREATE TABLE projects (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    title VARCHAR(200) NOT NULL,
    description VARCHAR(1000),
    owner_id UUID NOT NULL REFERENCES users(id),
    created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    is_active BOOLEAN DEFAULT true
);

-- Tasks table
CREATE TABLE tasks (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    title VARCHAR(200) NOT NULL,
    description VARCHAR(2000),
    status INTEGER NOT NULL DEFAULT 1, -- TaskStatus enum value
    project_id UUID NOT NULL REFERENCES projects(id),
    assigned_user_id UUID REFERENCES users(id),
    created_by_user_id UUID NOT NULL REFERENCES users(id),
    created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    "order" INTEGER DEFAULT 0,
    metadata JSONB DEFAULT '{}'
);

-- Comments table
CREATE TABLE comments (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    content VARCHAR(500) NOT NULL,
    task_id UUID NOT NULL REFERENCES tasks(id),
    author_user_id UUID NOT NULL REFERENCES users(id),
    created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    is_edited BOOLEAN DEFAULT false,
    edited_by_user_id UUID REFERENCES users(id),
    edited_at TIMESTAMP WITH TIME ZONE
);
```

## Indexes and Constraints

### Performance Indexes

```sql
-- Task queries by project and status
CREATE INDEX idx_tasks_project_status ON tasks(project_id, status);

-- Task assignment queries
CREATE INDEX idx_tasks_assigned_user ON tasks(assigned_user_id) WHERE assigned_user_id IS NOT NULL;

-- Comment queries by task
CREATE INDEX idx_comments_task_created ON comments(task_id, created_at);

-- User queries by role
CREATE INDEX idx_users_role ON users(role) WHERE is_active = true;

-- Full-text search on tasks
CREATE INDEX idx_tasks_search ON tasks USING gin(to_tsvector('english', title || ' ' || COALESCE(description, '')));

-- JSONB metadata queries
CREATE INDEX idx_tasks_metadata ON tasks USING gin(metadata);
```

### Data Constraints

```sql
-- Check constraints
ALTER TABLE tasks ADD CONSTRAINT chk_status_valid CHECK (status BETWEEN 1 AND 4);
ALTER TABLE tasks ADD CONSTRAINT chk_order_non_negative CHECK ("order" >= 0);
ALTER TABLE comments ADD CONSTRAINT chk_content_length CHECK (LENGTH(TRIM(content)) > 0);

-- Unique constraints
ALTER TABLE projects ADD CONSTRAINT uq_project_title_owner UNIQUE (title, owner_id) WHERE is_active = true;
```

## Entity Framework Configuration

### DbContext Configuration

```csharp
public class TaskifyDbContext : DbContext
{
    public TaskifyDbContext(DbContextOptions<TaskifyDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Project> Projects { get; set; }
    public DbSet<Task> Tasks { get; set; }
    public DbSet<Comment> Comments { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configure User entity
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Role).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.Email).IsUnique();
        });

        // Configure Project entity
        modelBuilder.Entity<Project>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.HasOne(e => e.Owner)
                  .WithMany(e => e.OwnedProjects)
                  .HasForeignKey(e => e.OwnerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure Task entity
        modelBuilder.Entity<Task>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Metadata).HasColumnType("jsonb");
            entity.HasOne(e => e.Project)
                  .WithMany(e => e.Tasks)
                  .HasForeignKey(e => e.ProjectId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.AssignedUser)
                  .WithMany(e => e.AssignedTasks)
                  .HasForeignKey(e => e.AssignedUserId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure Comment entity
        modelBuilder.Entity<Comment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Content).IsRequired().HasMaxLength(500);
            entity.HasOne(e => e.Task)
                  .WithMany(e => e.Comments)
                  .HasForeignKey(e => e.TaskId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.AuthorUser)
                  .WithMany(e => e.Comments)
                  .HasForeignKey(e => e.AuthorUserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure query filters for soft delete
        modelBuilder.Entity<Project>().HasQueryFilter(e => e.IsActive);
        modelBuilder.Entity<User>().HasQueryFilter(e => e.IsActive);
    }
}
```

## Seed Data

### Predefined Users

```csharp
public static class SeedData
{
    public static readonly List<User> PredefinedUsers = new()
    {
        new User
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Name = "Sarah Chen",
            Role = "Product Manager",
            Email = "sarah.chen@taskify.com"
        },
        new User
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Name = "Alex Johnson",
            Role = "Engineer",
            Email = "alex.johnson@taskify.com"
        },
        new User
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            Name = "Maya Patel",
            Role = "Engineer",
            Email = "maya.patel@taskify.com"
        },
        new User
        {
            Id = Guid.Parse("44444444-4444-4444-4444-444444444444"),
            Name = "David Kim",
            Role = "Engineer",
            Email = "david.kim@taskify.com"
        },
        new User
        {
            Id = Guid.Parse("55555555-5555-5555-5555-555555555555"),
            Name = "Emma Rodriguez",
            Role = "Engineer",
            Email = "emma.rodriguez@taskify.com"
        }
    };

    public static readonly List<Project> SampleProjects = new()
    {
        new Project
        {
            Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Title = "Mobile App Redesign",
            Description = "Complete redesign of the mobile application UI/UX",
            OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111")
        },
        new Project
        {
            Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            Title = "API Performance Optimization",
            Description = "Improve API response times and reduce server load",
            OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111")
        },
        new Project
        {
            Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            Title = "User Authentication System",
            Description = "Implement secure user authentication and authorization",
            OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111")
        }
    };
}
```

## Data Validation Rules

### Business Logic Validation

```csharp
public class TaskValidationRules
{
    public static ValidationResult ValidateTaskAssignment(Task task, User? assignedUser)
    {
        var errors = new List<string>();

        if (assignedUser != null && !assignedUser.IsActive)
            errors.Add("Cannot assign tasks to inactive users");

        if (string.IsNullOrWhiteSpace(task.Title))
            errors.Add("Task title is required");

        if (task.Title?.Length > 200)
            errors.Add("Task title cannot exceed 200 characters");

        return new ValidationResult(errors.Any() ? string.Join("; ", errors) : null);
    }

    public static ValidationResult ValidateComment(Comment comment)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(comment.Content))
            errors.Add("Comment content is required");

        if (comment.Content?.Length > 500)
            errors.Add("Comment cannot exceed 500 characters");

        return new ValidationResult(errors.Any() ? string.Join("; ", errors) : null);
    }
}
```

## Migration Strategy

### EF Core Migrations

1. **Initial Migration**: Create base schema with all entities
2. **Seed Data Migration**: Insert predefined users and sample projects
3. **Index Migration**: Add performance indexes
4. **Future Migrations**: Add constraints and additional features as needed

### Data Migration Safety

- Always backup database before applying migrations
- Use transaction scope for atomic migrations
- Test migrations on staging environment first
- Implement rollback strategies for each migration