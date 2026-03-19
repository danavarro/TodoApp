# CLAUDE.md — TodoApp Codebase Guide

## Overview

TodoApp is a **Blazor Server** web application (.NET 10) that provides a task management interface backed by SQLite via Entity Framework Core. It uses Interactive Server rendering for real-time UI updates without page reloads.

---

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core / Blazor Server (.NET 10) |
| Database | SQLite (`todo.db`) |
| ORM | Entity Framework Core 10.0.5 |
| UI Styling | Bootstrap 5 (bundled in `wwwroot/lib/`) |
| Render Mode | `InteractiveServer` (SignalR-based) |

---

## Project Structure

```
TodoApp/
├── Program.cs                    # App bootstrap, DI registration, middleware
├── TodoApp.csproj                # Project file (.NET 10, nullable enabled)
├── appsettings.json              # Logging config (no connection string — hardcoded in Program.cs)
├── appsettings.Development.json  # Dev overrides
├── Properties/
│   └── launchSettings.json       # Dev server: http://localhost:5265
│
├── Models/
│   └── TodoItem.cs               # Core domain model
│
├── Data/
│   └── AppDbContext.cs           # EF Core DbContext (primary constructor pattern)
│
├── Services/
│   └── TodoService.cs            # Business logic / data access layer
│
├── Components/
│   ├── _Imports.razor            # Global using statements for all components
│   ├── App.razor                 # Root HTML shell, loads CSS/JS
│   ├── Routes.razor              # Blazor router
│   ├── Layout/
│   │   ├── MainLayout.razor      # App shell with sidebar nav
│   │   ├── NavMenu.razor         # Sidebar navigation links
│   │   └── ReconnectModal.razor  # SignalR reconnect UI
│   └── Pages/
│       ├── Home.razor            # / — landing page
│       ├── Todos.razor           # /todos — main todo feature page
│       ├── Counter.razor         # /counter — default Blazor sample
│       ├── Weather.razor         # /weather — default Blazor sample
│       ├── Error.razor           # Error handler
│       └── NotFound.razor        # 404 page
│
└── wwwroot/
    ├── app.css                   # Global custom styles
    ├── favicon.png
    └── lib/bootstrap/            # Bootstrap 5 static assets
```

---

## Domain Model

### `TodoItem` (`Models/TodoItem.cs`)

```csharp
public class TodoItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;   // required
    public string? Description { get; set; }             // optional
    public bool IsCompleted { get; set; }
    public string Category { get; set; } = "General";   // defaults to "General"
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
```

- `CreatedAt` is stored in UTC; displayed via `.ToLocalTime()` in the UI.
- `Category` is a free-text string — no enum or foreign key constraint.

---

## Data Layer

### `AppDbContext` (`Data/AppDbContext.cs`)

- Uses the **primary constructor** pattern (C# 12).
- Single `DbSet<TodoItem> TodoItems`.
- No explicit `OnModelCreating` — relies on EF Core conventions.

### Database Initialization (`Program.cs`)

```csharp
db.Database.EnsureCreated();
```

- Called at startup; creates the schema if the database doesn't exist.
- **No migrations** are used — `EnsureCreated()` is the only mechanism.
- The SQLite file (`todo.db`) is created in the application's working directory.

> **Important:** If you need schema changes, either delete `todo.db` (losing all data) or add a proper EF Core migration. Do not mix `EnsureCreated()` with `Migrate()`.

---

## Service Layer

### `TodoService` (`Services/TodoService.cs`)

Registered as **scoped** in DI. All methods are async.

| Method | Description |
|---|---|
| `GetAllAsync(category?, completed?)` | Returns todos filtered by category and/or completion status, ordered by `CreatedAt` descending |
| `GetCategoriesAsync()` | Returns distinct category names sorted alphabetically |
| `CreateAsync(item)` | Persists a new todo and returns it with the generated `Id` |
| `UpdateAsync(item)` | Updates an existing todo (full replace) |
| `DeleteAsync(id)` | Deletes by ID; no-op if not found |
| `ToggleCompletedAsync(id)` | Flips `IsCompleted`; no-op if not found |

Filter logic in `GetAllAsync`:
- Category `"Todas"` (Spanish: "All") is treated as no filter.
- `completed = null` returns all items regardless of status.

---

## UI Layer — Todos Page (`Components/Pages/Todos.razor`)

Route: `/todos`, render mode: `InteractiveServer`.

Key state variables:
- `todos` — current list loaded from DB
- `categories` — distinct categories for the filter dropdown
- `filterCategory` / `filterCompleted` — bound to `<select>` elements; trigger `LoadTodos()` via `@bind:after`
- `showForm` — controls add/edit form visibility
- `editingItem` — `null` when adding, set to the item being edited
- `formItem` — a **copy** of the item used for the form (avoids mutating the list directly)

Form handling:
- Uses Blazor's `<EditForm>` with `<DataAnnotationsValidator>`.
- On submit: calls `CreateAsync` or `UpdateAsync` depending on whether `editingItem` is null.
- After save/delete/toggle: always reloads the full list with `LoadTodos()`.

---

## Development Workflow

### Prerequisites

- .NET 10 SDK

### Run locally

```bash
dotnet run
```

App starts at `http://localhost:5265` (defined in `Properties/launchSettings.json`).

### Build

```bash
dotnet build
```

### Publish

```bash
dotnet publish -c Release
```

The SQLite database file (`todo.db`) is **not** included in source control — it is created at runtime.

---

## Conventions & Patterns

1. **Primary constructors**: Both `AppDbContext` and `TodoService` use C# 12 primary constructors for DI injection.

2. **Scoped services**: `AppDbContext` and `TodoService` are both scoped — one instance per Blazor circuit/request.

3. **No repository pattern**: `TodoService` directly uses `AppDbContext`; no additional abstraction layer.

4. **Form isolation**: The edit form works on a copy (`formItem`) of the selected `TodoItem`, not the original reference, to avoid dirty state if the user cancels.

5. **UI language**: The UI text is in **Spanish** (e.g., "Mis Tareas", "Todas las categorías", "Guardar"). Keep new UI strings consistent with this.

6. **No migrations**: Schema management is via `EnsureCreated()`. If the model changes, the simplest approach is deleting and recreating the database during development.

7. **Bootstrap utility classes**: All layout/styling uses Bootstrap 5 utility classes directly in Razor markup. Avoid adding custom CSS unless Bootstrap cannot cover the requirement.

8. **Implicit usings**: Global namespaces for all Razor components are declared in `Components/_Imports.razor`. Add new project namespaces there rather than repeating `@using` in individual components.

---

## Key Files to Know

| File | Why it matters |
|---|---|
| `Program.cs` | DI wiring, DB init, middleware pipeline |
| `Models/TodoItem.cs` | Only domain model — any new fields go here |
| `Services/TodoService.cs` | All DB operations — extend here for new queries |
| `Components/Pages/Todos.razor` | Entire todo feature UI + code-behind |
| `Data/AppDbContext.cs` | Add new `DbSet<>` here for new entities |
| `Components/_Imports.razor` | Add global usings here |
