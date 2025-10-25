using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

// Complete working example of EF Core 8.0 JSONB configuration
namespace TaskManagementExample
{
    // Complex types for JSONB storage
    [ComplexType]
    public class TaskMetadata
    {
        public string Priority { get; set; } = "Medium";
        public List<string> Tags { get; set; } = new();
        public Dictionary<string, object> CustomFields { get; set; } = new();
        public DateTime? DueDate { get; set; }
        public TimeSpan? EstimatedDuration { get; set; }
        public TaskStatus Status { get; set; }
        public string Category { get; set; }
        public int Complexity { get; set; } = 1;
    }

    [ComplexType]
    public class TaskAssignment
    {
        public string AssignedTo { get; set; }
        public DateTime AssignedAt { get; set; }
        public string AssignedBy { get; set; }
        public List<string> Reviewers { get; set; } = new();
    }

    [ComplexType]
    public class TaskProgress
    {
        public int PercentageComplete { get; set; }
        public List<TaskMilestone> Milestones { get; set; } = new();
        public string CurrentStage { get; set; }
        public DateTime? LastUpdated { get; set; }
        public string Notes { get; set; }
    }

    public class TaskMilestone
    {
        public string Name { get; set; }
        public DateTime? CompletedAt { get; set; }
        public bool IsRequired { get; set; }
        public int Weight { get; set; } = 1;
    }

    public enum TaskStatus
    {
        NotStarted,
        InProgress,
        InReview,
        Completed,
        Blocked,
        Cancelled
    }

    // Main Task entity
    public class Task
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }

        // JSONB complex properties
        public TaskMetadata Metadata { get; set; }
        public TaskAssignment Assignment { get; set; }
        public TaskProgress Progress { get; set; }

        // Regular properties
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string CreatedBy { get; set; }

        // Simple collections as JSONB
        [Column(TypeName = "jsonb")]
        public List<string> Dependencies { get; set; } = new();

        [Column(TypeName = "jsonb")]
        public Dictionary<string, object> ExtendedProperties { get; set; } = new();
    }

    // DbContext with complete JSONB configuration
    public class TaskDbContext : DbContext
    {
        public DbSet<Task> Tasks { get; set; }

        public TaskDbContext(DbContextOptions<TaskDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Task entity
            ConfigureTaskEntity(modelBuilder);
        }

        private void ConfigureTaskEntity(ModelBuilder modelBuilder)
        {
            // Basic table configuration
            modelBuilder.Entity<Task>(entity =>
            {
                entity.ToTable("Tasks");
                entity.HasKey(t => t.Id);
                entity.Property(t => t.Id).ValueGeneratedOnAdd();
                entity.Property(t => t.Title).IsRequired().HasMaxLength(200);
                entity.Property(t => t.Description).HasMaxLength(2000);
                entity.Property(t => t.CreatedBy).HasMaxLength(100);
            });

            // Configure JSONB complex properties
            modelBuilder.Entity<Task>()
                .ComplexProperty(t => t.Metadata, b =>
                {
                    b.ToJson();
                    b.Property(m => m.Priority).HasDefaultValue("Medium");
                    b.Property(m => m.Status).HasDefaultValue(TaskStatus.NotStarted);
                    b.Property(m => m.Complexity).HasDefaultValue(1);
                });

            modelBuilder.Entity<Task>()
                .ComplexProperty(t => t.Assignment, b =>
                {
                    b.ToJson();
                    b.Property(a => a.AssignedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
                });

            modelBuilder.Entity<Task>()
                .ComplexProperty(t => t.Progress, b =>
                {
                    b.ToJson();
                    b.Property(p => p.PercentageComplete).HasDefaultValue(0);
                    b.Property(p => p.LastUpdated).HasDefaultValueSql("CURRENT_TIMESTAMP");
                });

            // Configure JSONB simple collections
            modelBuilder.Entity<Task>()
                .Property(t => t.Dependencies)
                .HasColumnType("jsonb")
                .HasDefaultValue(new List<string>());

            modelBuilder.Entity<Task>()
                .Property(t => t.ExtendedProperties)
                .HasColumnType("jsonb")
                .HasDefaultValue(new Dictionary<string, object>());

            // Configure indexes for performance
            ConfigureJsonbIndexes(modelBuilder);

            // Configure constraints and default values
            modelBuilder.Entity<Task>()
                .Property(t => t.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .ValueGeneratedOnAdd();

            modelBuilder.Entity<Task>()
                .Property(t => t.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .ValueGeneratedOnAddOrUpdate();
        }

        private void ConfigureJsonbIndexes(ModelBuilder modelBuilder)
        {
            // Basic GIN index for general JSONB queries
            modelBuilder.Entity<Task>()
                .HasIndex("Metadata")
                .HasMethod("gin")
                .HasOperators("jsonb_ops")
                .HasName("ix_tasks_metadata_gin");

            // Path-specific GIN index for better performance on specific paths
            modelBuilder.Entity<Task>()
                .HasIndex("Metadata")
                .HasMethod("gin")
                .HasOperators("jsonb_path_ops")
                .HasName("ix_tasks_metadata_path");

            // Expression indexes for commonly queried properties
            modelBuilder.Entity<Task>()
                .HasIndex("Metadata->>'Priority'")
                .HasName("ix_tasks_metadata_priority");

            modelBuilder.Entity<Task>()
                .HasIndex("Metadata->>'Status'")
                .HasName("ix_tasks_metadata_status");

            modelBuilder.Entity<Task>()
                .HasIndex("Metadata->>'Category'")
                .HasName("ix_tasks_metadata_category");

            modelBuilder.Entity<Task>()
                .HasIndex("Assignment->>'AssignedTo'")
                .HasName("ix_tasks_assignment_assignedto");

            // Composite indexes for common query patterns
            modelBuilder.Entity<Task>()
                .HasIndex(new[] { "Metadata->>'Status'", "Metadata->>'Priority'" })
                .HasName("ix_tasks_status_priority");

            modelBuilder.Entity<Task>()
                .HasIndex(new[] { "CreatedAt", "Metadata->>'Priority'" })
                .HasName("ix_tasks_created_priority");

            modelBuilder.Entity<Task>()
                .HasIndex(new[] { "Assignment->>'AssignedTo'", "Metadata->>'Status'" })
                .HasName("ix_tasks_assigned_status");

            // Index on array elements
            modelBuilder.Entity<Task>()
                .HasIndex("Metadata->'Tags'")
                .HasMethod("gin")
                .HasName("ix_tasks_metadata_tags");

            modelBuilder.Entity<Task>()
                .HasIndex("Dependencies")
                .HasMethod("gin")
                .HasName("ix_tasks_dependencies");
        }

        // Override SaveChanges to automatically update UpdatedAt
        public override int SaveChanges()
        {
            UpdateTimestamps();
            return base.SaveChanges();
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            UpdateTimestamps();
            return await base.SaveChangesAsync(cancellationToken);
        }

        private void UpdateTimestamps()
        {
            var entries = ChangeTracker.Entries<Task>();
            foreach (var entry in entries)
            {
                if (entry.State == EntityState.Added || entry.State == EntityState.Modified)
                {
                    entry.Property(t => t.UpdatedAt).CurrentValue = DateTime.UtcNow;
                }
            }
        }
    }

    // Repository pattern for common operations
    public class TaskRepository
    {
        private readonly TaskDbContext _context;

        public TaskRepository(TaskDbContext context)
        {
            _context = context;
        }

        // Query methods demonstrating JSONB usage
        public async Task<List<Task>> GetTasksByPriorityAsync(string priority)
        {
            return await _context.Tasks
                .Where(t => t.Metadata.Priority == priority)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Task>> GetTasksByStatusAsync(TaskStatus status)
        {
            return await _context.Tasks
                .Where(t => t.Metadata.Status == status)
                .Include(t => t.Metadata.Tags) // Include JSONB navigation
                .ToListAsync();
        }

        public async Task<List<Task>> GetTasksByAssigneeAsync(string assignee)
        {
            return await _context.Tasks
                .Where(t => t.Assignment.AssignedTo == assignee)
                .Where(t => t.Metadata.Status != TaskStatus.Completed)
                .OrderBy(t => t.Metadata.DueDate)
                .ToListAsync();
        }

        public async Task<List<Task>> GetTasksWithTagAsync(string tag)
        {
            return await _context.Tasks
                .Where(t => t.Metadata.Tags.Contains(tag))
                .Where(t => t.Metadata.Status == TaskStatus.InProgress)
                .ToListAsync();
        }

        public async Task<List<Task>> GetOverdueTasksAsync()
        {
            var now = DateTime.UtcNow;
            return await _context.Tasks
                .Where(t => t.Metadata.DueDate.HasValue)
                .Where(t => t.Metadata.DueDate < now)
                .Where(t => t.Metadata.Status != TaskStatus.Completed)
                .Where(t => t.Metadata.Status != TaskStatus.Cancelled)
                .OrderBy(t => t.Metadata.DueDate)
                .ToListAsync();
        }

        public async Task<List<Task>> GetTasksByCategoryAsync(string category)
        {
            return await _context.Tasks
                .Where(t => t.Metadata.Category == category)
                .OrderByDescending(t => t.Metadata.Priority)
                .ThenBy(t => t.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Task>> GetHighComplexityTasksAsync(int minComplexity)
        {
            return await _context.Tasks
                .Where(t => t.Metadata.Complexity >= minComplexity)
                .Where(t => t.Metadata.Status == TaskStatus.NotStarted)
                .ToListAsync();
        }

        public async Task<List<Task>> SearchTasksByCustomFieldAsync(string fieldName, object value)
        {
            return await _context.Tasks
                .Where(t => EF.Functions.JsonContains(t.Metadata.CustomFields, $"\"{fieldName}\": \"{value}\""))
                .ToListAsync();
        }

        // Advanced queries using JSONB operators
        public async Task<List<Task>> GetTasksWithDependenciesAsync()
        {
            return await _context.Tasks
                .Where(t => t.Dependencies.Any())
                .ToListAsync();
        }

        public async Task<Dictionary<string, int>> GetTaskStatusCountAsync()
        {
            return await _context.Tasks
                .GroupBy(t => t.Metadata.Status)
                .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count);
        }

        public async Task<List<Task>> GetTasksProgressInRangeAsync(int minProgress, int maxProgress)
        {
            return await _context.Tasks
                .Where(t => t.Progress.PercentageComplete >= minProgress)
                .Where(t => t.Progress.PercentageComplete <= maxProgress)
                .ToListAsync();
        }
    }

    // Example usage
    public class TaskService
    {
        private readonly TaskDbContext _context;
        private readonly TaskRepository _repository;

        public TaskService(TaskDbContext context)
        {
            _context = context;
            _repository = new TaskRepository(context);
        }

        public async Task<Task> CreateTaskAsync(Task task)
        {
            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();
            return task;
        }

        public async Task<Task> UpdateTaskAsync(Task task)
        {
            _context.Tasks.Update(task);
            await _context.SaveChangesAsync();
            return task;
        }

        public async Task<List<Task>> GetDashboardTasksAsync(string userId)
        {
            var tasks = new List<Task>();

            // Get assigned tasks
            var assignedTasks = await _repository.GetTasksByAssigneeAsync(userId);
            tasks.AddRange(assignedTasks);

            // Get high priority unassigned tasks
            var highPriorityTasks = await _repository.GetTasksByPriorityAsync("High");
            tasks.AddRange(highPriorityTasks.Where(t => t.Assignment.AssignedTo == null));

            // Get overdue tasks
            var overdueTasks = await _repository.GetOverdueTasksAsync();
            tasks.AddRange(overdueTasks);

            return tasks.Distinct().ToList();
        }
    }
}