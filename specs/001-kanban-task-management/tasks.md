# Tasks: Taskify Kanban Management System

**Input**: Design documents from `/specs/001-kanban-task-management/`
**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/
**Tests**: Test tasks included based on testing strategy defined in plan.md (80% unit, 70% integration coverage targets)

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions

- **.NET Aspire Solution**: Multiple projects with clear separation
- **Aspire.AppHost/**: Orchestration host
- **Taskify.Web/**: Blazor Server frontend
- **Taskify.Api/**: ASP.NET Core REST API
- **Taskify.Shared/**: Shared models and contracts
- **tests/**: Unit, integration, and end-to-end tests

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: .NET Aspire project initialization and basic structure

- [ ] T001 Create .NET 8.0 solution structure per implementation plan
- [ ] T002 Initialize Aspire.AppHost project with .NET Aspire 8.0 dependencies in Aspire.AppHost/Aspire.AppHost.csproj
- [ ] T003 [P] Initialize Taskify.Web Blazor Server project with Radzen.Blazor 4.15.6 in Taskify.Web/Taskify.Web.csproj
- [ ] T004 [P] Initialize Taskify.Api ASP.NET Core project with SignalR and EF Core dependencies in Taskify.Api/Taskify.Api.csproj
- [ ] T005 [P] Initialize Taskify.Shared project for models and DTOs in Taskify.Shared/Taskify.Shared.csproj
- [ ] T006 [P] Initialize testing projects (Unit, Integration, EndToEnd) with xUnit 2.6.5 and Playwright in Taskify.UnitTests/Taskify.UnitTests.csproj
- [ ] T007 [P] Configure code formatting with dotnet format and zero warnings policy in .editorconfig
- [ ] T008 [P] Setup code quality tooling (SonarQube integration, complexity analysis <= 10) in .github/workflows/quality.yml
- [ ] T009 [P] Configure performance monitoring with OpenTelemetry in Taskify.Api/Program.cs
- [ ] T010 [P] Setup accessibility testing tools (Playwright accessibility, WCAG 2.1 AA compliance) in Taskify.EndToEndTests/Tests/Accessibility/

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core infrastructure that MUST be complete before ANY user story can be implemented

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [ ] T011 Setup PostgreSQL 15+ connection with Entity Framework Core 8.0 and Npgsql 8.0.5 in Taskify.Api/Data/TaskifyDbContext.cs
- [ ] T012 [P] Implement EF Core entities for User, Project, Task, and Comment in Taskify.Shared/Models/
- [ ] T013 [P] Configure EF Core JSONB mapping for TaskMetadata without ValueConverters in Taskify.Api/Data/TaskifyDbContext.cs
- [ ] T014 Create and apply initial database migration in Taskify.Api/Data/Migrations/
- [ ] T015 [P] Setup seed data with 5 predefined users and 3 sample projects in Taskify.Api/Data/SeedData.cs
- [ ] T016 [P] Implement base service interfaces and repository pattern in Taskify.Api/Services/
- [ ] T017 [P] Setup SignalR hub for real-time Kanban updates in Taskify.Api/Hubs/KanbanHub.cs
- [ ] T018 [P] Configure .NET Aspire orchestration with service references in Aspire.AppHost/Program.cs
- [ ] T019 Configure error handling and logging infrastructure in Taskify.Api/Program.cs
- [ ] T020 Setup environment configuration management with appsettings.Development.json in Taskify.Api/appsettings.Development.json

**Checkpoint**: Foundation ready - user story implementation can now begin in parallel

---

## Phase 3: User Story 1 - User Selection and Project Access (Priority: P1) 🎯 MVP

**Goal**: Users can launch Taskify, select their identity from 5 predefined team members, view all available projects, and navigate to any project's Kanban board without authentication.

**Independent Test**: Launch application, select each of the 5 predefined users, verify project list displays 3 sample projects, and successfully navigate to each project's Kanban board.

### Tests for User Story 1

> **NOTE: Write these tests FIRST, ensure they FAIL before implementation**

- [ ] T021 [P] [US1] Unit test for user selection logic in Taskify.UnitTests/Services/UserSelectionServiceTests.cs
- [ ] T022 [P] [US1] Integration test for user authentication flow in Taskify.IntegrationTests/Controllers/AuthControllerTests.cs
- [ ] T023 [P] [US1] Contract test for projects API endpoint in Taskify.IntegrationTests/Contracts/ProjectsApiTests.cs
- [ ] T024 [P] [US1] Performance test for project list loading (P95 < 200ms requirement) in Taskify.UnitTests/Performance/ProjectLoadingTests.cs
- [ ] T025 [P] [US1] Accessibility test for user selection screen (WCAG 2.1 AA requirement) in Taskify.EndToEndTests/Tests/Accessibility/UserSelectionAccessibilityTests.cs

### Implementation for User Story 1

- [ ] T026 [P] [US1] Create User model and validation in Taskify.Shared/Models/User.cs (complexity <= 10)
- [ ] T027 [P] [US1] Create Project model and validation in Taskify.Shared/Models/Project.cs (complexity <= 10)
- [ ] T028 [US1] Implement UserService for user management in Taskify.Api/Services/UserService.cs (depends on T026)
- [ ] T029 [US1] Implement ProjectService for project management in Taskify.Api/Services/ProjectService.cs (depends on T027)
- [ ] T030 [US1] Create UsersController for user selection endpoint in Taskify.Api/Controllers/UsersController.cs
- [ ] T031 [US1] Create ProjectsController for project listing and navigation in Taskify.Api/Controllers/ProjectsController.cs
- [ ] T032 [US1] Implement user selection Blazor component in Taskify.Web/Components/Layout/UserSelector.razor
- [ ] T033 [US1] Implement project list Blazor component in Taskify.Web/Pages/Projects.razor
- [ ] T034 [US1] Add user session management in Taskify.Web/Services/SessionService.cs
- [ ] T035 [US1] Connect Blazor components to API endpoints in Taskify.Web/Program.cs
- [ ] T036 [US1] Add validation and error handling with user-friendly messages
- [ ] T037 [US1] Add structured logging and monitoring for user story 1 operations
- [ ] T038 [US1] Verify code coverage >= 80% unit, >= 70% integration
- [ ] T039 [US1] Performance optimization (ensure P95 < 200ms for critical paths)

**Checkpoint**: At this point, User Story 1 should be fully functional, testable independently, and meet all quality gates

---

## Phase 4: User Story 2 - Kanban Board Interaction and Task Management (Priority: P1)

**Goal**: Users can view tasks arranged in standard Kanban columns (To Do, In Progress, In Review, Done), interact with tasks through drag-and-drop functionality to change task status, and see visually distinguished assigned tasks.

**Independent Test**: Open any project's Kanban board, drag tasks between columns, verify visual indicators for personally assigned tasks, and confirm real-time updates across multiple browser sessions.

### Tests for User Story 2

- [ ] T040 [P] [US2] Unit test for task status changes in Taskify.UnitTests/Services/TaskServiceTests.cs
- [ ] T041 [P] [US2] Integration test for drag-and-drop task movement in Taskify.IntegrationTests/Controllers/TaskControllerTests.cs
- [ ] T042 [P] [US2] Contract test for task management API endpoints in Taskify.IntegrationTests/Contracts/TasksApiTests.cs
- [ ] T043 [P] [US2] Performance test for drag-and-drop operations (P95 < 100ms requirement) in Taskify.UnitTests/Performance/DragDropTests.cs
- [ ] T044 [P] [US2] Accessibility test for Kanban board interaction (WCAG 2.1 AA requirement) in Taskify.EndToEndTests/Tests/Accessibility/KanbanAccessibilityTests.cs

### Implementation for User Story 2

- [ ] T045 [P] [US2] Create Task model and TaskStatus enum in Taskify.Shared/Models/Task.cs (complexity <= 10)
- [ ] T046 [P] [US2] Create TaskMetadata value object for JSONB storage in Taskify.Shared/Models/TaskMetadata.cs
- [ ] T047 [US2] Implement TaskService for task management in Taskify.Api/Services/TaskService.cs (depends on T045, T046)
- [ ] T048 [US1] Enhance ProjectService to include task relationships in Taskify.Api/Services/ProjectService.cs
- [ ] T049 [US2] Create TasksController for task CRUD operations in Taskify.Api/Controllers/TasksController.cs
- [ ] T050 [US2] Implement task movement endpoint in Taskify.Api/Controllers/TasksController.cs (PUT /tasks/{id}/move)
- [ ] T051 [US2] Create KanbanBoard Blazor component in Taskify.Web/Components/Kanban/KanbanBoard.razor
- [ ] T052 [US2] Create TaskCard Blazor component with drag-and-drop in Taskify.Web/Components/Kanban/TaskCard.razor
- [ ] T053 [US2] Create TaskColumn Blazor component for Kanban columns in Taskify.Web/Components/Kanban/TaskColumn.razor
- [ ] T054 [US2] Create ProjectBoard page component in Taskify.Web/Pages/ProjectBoard.razor
- [ ] T055 [US2] Implement drag-and-drop functionality with Radzen components in TaskCard.razor
- [ ] T056 [US2] Add real-time SignalR integration for task movements in Taskify.Web/Services/KanbanSignalRService.cs
- [ ] T057 [US2] Implement visual distinction for assigned tasks in TaskCard.razor
- [ ] T058 [US2] Connect Kanban components to SignalR hub for real-time updates
- [ ] T059 [US2] Add validation and error handling for drag-and-drop operations
- [ ] T060 [US2] Add structured logging and monitoring for user story 2 operations
- [ ] T061 [US2] Verify code coverage >= 80% unit, >= 70% integration
- [ ] T062 [US2] Performance optimization (ensure P95 < 100ms for drag-drop)

**Checkpoint**: At this point, User Stories 1 AND 2 should both work independently

---

## Phase 5: User Story 3 - Task Assignment and Commenting System (Priority: P2)

**Goal**: Users can assign tasks to any of the five predefined team members and manage comments on tasks, including adding unlimited comments, editing their own comments, and deleting their own comments (but not others' comments).

**Independent Test**: Create tasks, assign them to different users, add comments, and verify the edit/delete permissions work correctly for comment ownership across different user sessions.

### Tests for User Story 3

- [ ] T063 [P] [US3] Unit test for comment ownership validation in Taskify.UnitTests/Services/CommentServiceTests.cs
- [ ] T064 [P] [US3] Integration test for task assignment functionality in Taskify.IntegrationTests/Controllers/TaskControllerTests.cs
- [ ] T065 [P] [US3] Contract test for comments API endpoints in Taskify.IntegrationTests/Contracts/CommentsApiTests.cs
- [ ] T066 [P] [US3] Unit test for comment edit/delete permissions in Taskify.UnitTests/Services/CommentPermissionTests.cs
- [ ] T067 [P] [US3] Accessibility test for task assignment and commenting UI (WCAG 2.1 AA requirement) in Taskify.EndToEndTests/Tests/Accessibility/TaskDetailsAccessibilityTests.cs

### Implementation for User Story 3

- [ ] T068 [P] [US3] Create Comment model with ownership tracking in Taskify.Shared/Models/Comment.cs (complexity <= 10)
- [ ] T069 [US3] Implement CommentService for comment management in Taskify.Api/Services/CommentService.cs (depends on T068)
- [ ] T070 [US3] Enhance TaskService for task assignment functionality in Taskify.Api/Services/TaskService.cs
- [ ] T071 [US3] Create CommentsController for comment CRUD operations in Taskify.Api/Controllers/CommentsController.cs
- [ ] T072 [US3] Implement comment ownership validation in CommentService.cs
- [ ] T073 [US3] Create TaskDetails Blazor component for task information in Taskify.Web/Components/Kanban/TaskDetails.razor
- [ ] T074 [US3] Create CommentList Blazor component in Taskify.Web/Components/Shared/CommentList.razor
- [ ] T075 [US3] Create UserAvatar Blazor component for assignee display in Taskify.Web/Components/Shared/UserAvatar.razor
- [ ] T076 [US3] Implement task assignment UI in TaskDetails.razor
- [ ] T077 [US3] Implement comment creation and display in CommentList.razor
- [ ] T078 [US3] Implement comment editing functionality with ownership check
- [ ] T079 [US3] Implement comment deletion functionality with ownership check
- [ ] T080 [US3] Add real-time SignalR integration for comments and assignments
- [ ] T081 [US3] Add validation and error handling with 500 character limit for comments
- [ ] T082 [US3] Add structured logging and monitoring for user story 3 operations
- [ ] T083 [US3] Verify code coverage >= 80% unit, >= 70% integration
- [ ] T084 [US3] Performance optimization (ensure P95 < 200ms for comment operations)

**Checkpoint**: All user stories should now be independently functional

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Improvements that affect multiple user stories

- [ ] T085 [P] Generate OpenAPI specification from API controllers in Taskify.Api/swagger/
- [ ] T086 [P] Update API documentation to match generated OpenAPI spec in Taskify.Api/contracts/openapi.yaml
- [ ] T087 Code cleanup and refactoring (verify complexity <= 10 for all modules)
- [ ] T088 Performance optimization across all stories (validate P95 < 200ms for APIs, < 100ms for drag-drop)
- [ ] T089 [P] Additional unit tests for edge cases in Taskify.UnitTests/Services/ (ensure 80% coverage)
- [ ] T090 [P] Integration tests for all API endpoints in Taskify.IntegrationTests/Controllers/ (ensure 70% coverage)
- [ ] T091 Security hardening and input validation across all controllers
- [ ] T092 Accessibility audit (WCAG 2.1 AA compliance verification) in Taskify.EndToEndTests/Tests/Accessibility/
- [ ] T093 Technical debt analysis and reduction planning
- [ ] T094 Run quickstart.md validation and user journey testing in Taskify.EndToEndTests/Tests/UserJourney/
- [ ] T095 Implement error handling with toast notifications in Blazor components
- [ ] T096 Add comprehensive logging with structured format in Taskify.Api/Program.cs

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately
- **Foundational (Phase 2)**: Depends on Setup completion - BLOCKS all user stories
- **User Stories (Phase 3-5)**: All depend on Foundational phase completion
  - User stories can then proceed in parallel (if staffed)
  - Or sequentially in priority order (US1 → US2 → US3)
- **Polish (Phase 6)**: Depends on all desired user stories being complete

### User Story Dependencies

- **User Story 1 (P1)**: Can start after Foundational (Phase 2) - No dependencies on other stories
- **User Story 2 (P1)**: Can start after Foundational (Phase 2) - Integrates with US1 models but independently testable
- **User Story 3 (P2)**: Can start after Foundational (Phase 2) - Integrates with US1/US2 but independently testable

### Within Each User Story

- Tests MUST be written and FAIL before implementation (T021-T025, T040-T044, T063-T067)
- Models before services (T026-T027, T045-T046, T068)
- Services before controllers (T028-T029, T047, T069-T070)
- Core implementation before integration and UI components
- Story complete before moving to next priority

### Parallel Opportunities

- All Setup tasks (T002-T010) marked [P] can run in parallel
- All Foundational tasks (T011-T020) marked [P] can run in parallel (within Phase 2)
- Once Foundational phase completes, all user stories can start in parallel (if team capacity allows)
- All tests for a user story marked [P] can run in parallel
- Models within a story marked [P] can run in parallel
- Different user stories can be worked on in parallel by different team members

---

## Parallel Example: User Story 1

```bash
# Launch all tests for User Story 1 together (ensure they FAIL):
Task: "Unit test for user selection logic in Taskify.UnitTests/Services/UserSelectionServiceTests.cs"
Task: "Integration test for user authentication flow in Taskify.IntegrationTests/Controllers/AuthControllerTests.cs"
Task: "Contract test for projects API endpoint in Taskify.IntegrationTests/Contracts/ProjectsApiTests.cs"
Task: "Performance test for project list loading (P95 < 200ms requirement) in Taskify.UnitTests/Performance/ProjectLoadingTests.cs"

# Launch all models for User Story 1 together:
Task: "Create User model and validation in Taskify.Shared/Models/User.cs"
Task: "Create Project model and validation in Taskify.Shared/Models/Project.cs"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup (T001-T010)
2. Complete Phase 2: Foundational (T011-T020) - **CRITICAL - blocks all stories**
3. Complete Phase 3: User Story 1 (T021-T039)
4. **STOP and VALIDATE**: Test User Story 1 independently
5. Deploy/demo if ready

### Incremental Delivery

1. Complete Setup + Foundational → Foundation ready
2. Add User Story 1 → Test independently → Deploy/Demo (MVP!)
3. Add User Story 2 → Test independently → Deploy/Demo
4. Add User Story 3 → Test independently → Deploy/Demo
5. Each story adds value without breaking previous stories

### Parallel Team Strategy

With multiple developers:

1. Team completes Setup + Foundational together (T001-T020)
2. Once Foundational is done:
   - Developer A: User Story 1 (T021-T039)
   - Developer B: User Story 2 (T040-T062)
   - Developer C: User Story 3 (T063-T084)
3. Stories complete and integrate independently
4. Team completes Polish phase together (T085-T096)

---

## Technology Stack Summary

| Component | Version | Purpose |
|-----------|---------|---------|
| .NET | 8.0 LTS | Primary runtime and framework |
| .NET Aspire | 8.0.0 | Service orchestration and monitoring |
| ASP.NET Core | 8.0.11 | REST API and SignalR backend |
| Blazor Server | 8.0 | Real-time web UI |
| Entity Framework Core | 8.0.11 | Database ORM with JSONB support |
| PostgreSQL | 15.4+ | Primary database with JSONB columns |
| Npgsql | 8.0.5 | PostgreSQL provider for EF Core |
| SignalR | 8.0 | Real-time collaboration |
| Radzen.Blazor | 4.15.6 | UI components with drag-and-drop |
| xUnit | 2.6.5 | Unit and integration testing |
| Playwright | 1.45+ | End-to-end browser automation |

---

## Performance Requirements

- **Real-time Updates**: < 100ms for drag-and-drop operations
- **API Response**: P95 < 200ms for all endpoints
- **Database Queries**: Optimized indexes for task/project lookups
- **SignalR**: WebSocket transport with connection resiliency
- **Accessibility**: WCAG 2.1 AA compliance required
- **Code Coverage**: >= 80% unit, >= 70% integration

---

## Notes

- [P] tasks = different files, no dependencies
- [Story] label maps task to specific user story for traceability
- Each user story should be independently completable and testable
- Verify tests fail before implementing
- Commit after each task or logical group
- Stop at any checkpoint to validate story independently
- Avoid: vague tasks, same file conflicts, cross-story dependencies that break independence
- .NET Aspire orchestration manages service discovery and health monitoring
- PostgreSQL JSONB columns used for flexible task metadata storage
- Blazor Server provides real-time collaboration via SignalR circuits