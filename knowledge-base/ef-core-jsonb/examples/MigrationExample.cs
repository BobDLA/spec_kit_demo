using Microsoft.EntityFrameworkCore.Migrations;

// Migration examples for TaskManagement JSONB configuration
namespace TaskManagementExample.Migrations
{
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
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Metadata = table.Column<TaskMetadata>(type: "jsonb", nullable: false),
                    Assignment = table.Column<TaskAssignment>(type: "jsonb", nullable: false),
                    Progress = table.Column<TaskProgress>(type: "jsonb", nullable: false),
                    Dependencies = table.Column<List<string>>(type: "jsonb", nullable: false),
                    ExtendedProperties = table.Column<Dictionary<string, object>>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tasks", x => x.Id);
                });

            // Create JSONB indexes
            CreateJsonbIndexes(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Tasks");
        }

        private void CreateJsonbIndexes(MigrationBuilder migrationBuilder)
        {
            // Basic GIN index for general JSONB queries
            migrationBuilder.CreateIndex(
                name: "ix_tasks_metadata_gin",
                table: "Tasks",
                column: "Metadata",
                method: "gin");

            // Path-specific GIN index for better performance
            migrationBuilder.CreateIndex(
                name: "ix_tasks_metadata_path",
                table: "Tasks",
                column: "Metadata",
                method: "gin",
                operators: new[] { "jsonb_path_ops" });

            // Expression indexes for commonly queried properties
            migrationBuilder.CreateIndex(
                name: "ix_tasks_metadata_priority",
                table: "Tasks",
                column: "Metadata->>'Priority'");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_metadata_status",
                table: "Tasks",
                column: "Metadata->>'Status'");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_metadata_category",
                table: "Tasks",
                column: "Metadata->>'Category'");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_assignment_assignedto",
                table: "Tasks",
                column: "Assignment->>'AssignedTo'");

            // Composite indexes
            migrationBuilder.CreateIndex(
                name: "ix_tasks_status_priority",
                table: "Tasks",
                columns: new[] { "Metadata->>'Status'", "Metadata->>'Priority'" });

            migrationBuilder.CreateIndex(
                name: "ix_tasks_created_priority",
                table: "Tasks",
                columns: new[] { "CreatedAt", "Metadata->>'Priority'" });

            migrationBuilder.CreateIndex(
                name: "ix_tasks_assigned_status",
                table: "Tasks",
                columns: new[] { "Assignment->>'AssignedTo'", "Metadata->>'Status'" });

            // Index on array elements
            migrationBuilder.CreateIndex(
                name: "ix_tasks_metadata_tags",
                table: "Tasks",
                column: "Metadata->'Tags'",
                method: "gin");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_dependencies",
                table: "Tasks",
                column: "Dependencies",
                method: "gin");

            // Regular indexes
            migrationBuilder.CreateIndex(
                name: "IX_Tasks_CreatedAt",
                table: "Tasks",
                column: "CreatedAt");
        }
    }

    public partial class AddEnhancedJsonbFeatures : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add partial index for in-progress tasks
            migrationBuilder.Sql(
                @"CREATE INDEX ix_tasks_inprogress
                  ON tasks USING gin (Metadata->>'Status')
                  WHERE Metadata->>'Status' = 'InProgress'");

            // Add index for overdue tasks
            migrationBuilder.Sql(
                @"CREATE INDEX ix_tasks_overdue
                  ON tasks (Metadata->>'DueDate')
                  WHERE Metadata->>'DueDate' < CURRENT_TIMESTAMP
                  AND Metadata->>'Status' NOT IN ('Completed', 'Cancelled')");

            // Add index for high-priority unassigned tasks
            migrationBuilder.Sql(
                @"CREATE INDEX ix_tasks_highpriority_unassigned
                  ON tasks (CreatedAt DESC)
                  WHERE Metadata->>'Priority' = 'High'
                  AND Assignment->>'AssignedTo' IS NULL");

            // Add functional index for task age in days
            migrationBuilder.Sql(
                @"CREATE INDEX ix_tasks_age_days
                  ON tasks ((CURRENT_TIMESTAMP - CreatedAt))
                  WHERE Metadata->>'Status' = 'InProgress'");

            // Add JSONB path index for nested queries
            migrationBuilder.Sql(
                @"CREATE INDEX ix_tasks_metadata_milestones
                  ON tasks USING gin (Progress->'Milestones')
                  WHERE jsonb_typeof(Progress->'Milestones') = 'array'");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_tasks_inprogress");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_tasks_overdue");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_tasks_highpriority_unassigned");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_tasks_age_days");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_tasks_metadata_milestones");
        }
    }

    public partial class AddJsonbValidationConstraints : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add CHECK constraints for JSONB data validation
            migrationBuilder.Sql(
                @"ALTER TABLE tasks
                  ADD CONSTRAINT chk_metadata_priority
                  CHECK (Metadata->>'Priority' IN ('Low', 'Medium', 'High', 'Critical'))");

            migrationBuilder.Sql(
                @"ALTER TABLE tasks
                  ADD CONSTRAINT chk_metadata_status
                  CHECK (Metadata->>'Status' IN ('NotStarted', 'InProgress', 'InReview', 'Completed', 'Blocked', 'Cancelled'))");

            migrationBuilder.Sql(
                @"ALTER TABLE tasks
                  ADD CONSTRAINT chk_metadata_complexity
                  CHECK (CAST (Metadata->>'Complexity' AS integer) BETWEEN 1 AND 10)");

            migrationBuilder.Sql(
                @"ALTER TABLE tasks
                  ADD CONSTRAINT chk_progress_percentage
                  CHECK (CAST (Progress->>'PercentageComplete' AS integer) BETWEEN 0 AND 100)");

            migrationBuilder.Sql(
                @"ALTER TABLE tasks
                  ADD CONSTRAINT chk_due_date_future
                  CHECK (Metadata->>'DueDate' IS NULL
                         OR Metadata->>'DueDate' > CreatedAt)");

            // Add trigger for automatic UpdatedAt timestamp
            migrationBuilder.Sql(
                @"CREATE OR REPLACE FUNCTION update_updated_at_column()
                  RETURNS TRIGGER AS $$
                  BEGIN
                    NEW.""UpdatedAt"" = CURRENT_TIMESTAMP;
                    RETURN NEW;
                  END;
                  $$ language 'plpgsql';");

            migrationBuilder.Sql(
                @"CREATE TRIGGER update_tasks_updated_at
                  BEFORE UPDATE ON tasks
                  FOR EACH ROW EXECUTE FUNCTION update_updated_at_column();");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS update_tasks_updated_at ON tasks");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS update_updated_at_column()");

            migrationBuilder.Sql("ALTER TABLE tasks DROP CONSTRAINT IF EXISTS chk_due_date_future");
            migrationBuilder.Sql("ALTER TABLE tasks DROP CONSTRAINT IF EXISTS chk_progress_percentage");
            migrationBuilder.Sql("ALTER TABLE tasks DROP CONSTRAINT IF EXISTS chk_metadata_complexity");
            migrationBuilder.Sql("ALTER TABLE tasks DROP CONSTRAINT IF EXISTS chk_metadata_status");
            migrationBuilder.Sql("ALTER TABLE tasks DROP CONSTRAINT IF EXISTS chk_metadata_priority");
        }
    }

    public partial class AddJsonbComputedColumns : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add computed columns for commonly accessed JSONB properties
            migrationBuilder.AddColumn<string>(
                name: "Priority",
                table: "Tasks",
                type: "character varying(20)",
                nullable: true,
                computedColumnSql: "Metadata->>'Priority'",
                stored: false);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Tasks",
                type: "character varying(20)",
                nullable: true,
                computedColumnSql: "Metadata->>'Status'",
                stored: false);

            migrationBuilder.AddColumn<string>(
                name: "AssignedTo",
                table: "Tasks",
                type: "character varying(100)",
                nullable: true,
                computedColumnSql: "Assignment->>'AssignedTo'",
                stored: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DueDate",
                table: "Tasks",
                type: "timestamp with time zone",
                nullable: true,
                computedColumnSql: "(Metadata->>'DueDate')::timestamp with time zone",
                stored: false);

            // Add indexes on computed columns for faster access
            migrationBuilder.CreateIndex(
                name: "IX_Tasks_Priority",
                table: "Tasks",
                column: "Priority");

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_Status",
                table: "Tasks",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_AssignedTo",
                table: "Tasks",
                column: "AssignedTo");

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_DueDate",
                table: "Tasks",
                column: "DueDate");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tasks_DueDate",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_AssignedTo",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_Status",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_Priority",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "DueDate",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "AssignedTo",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "Priority",
                table: "Tasks");
        }
    }
}