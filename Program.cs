using Microsoft.EntityFrameworkCore;
using TodoApp.Components;
using TodoApp.Data;
using TodoApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=todo.db"));

builder.Services.AddScoped<TodoService>();

var app = builder.Build();

// Aplicar migraciones automáticamente al iniciar
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    // Migraciones incrementales (seguras: fallan silenciosamente si ya existen)
    var migrations = new[]
    {
        "ALTER TABLE \"TodoItems\" ADD COLUMN \"Status\" INTEGER NOT NULL DEFAULT 0",
        "ALTER TABLE \"TodoItems\" ADD COLUMN \"ScheduledDate\" TEXT NULL",
        "ALTER TABLE \"SubTasks\" ADD COLUMN \"Status\" INTEGER NOT NULL DEFAULT 0",
        // Migrar tareas ya completadas (IsCompleted=1) a Status=Done(3)
        "UPDATE \"TodoItems\" SET \"Status\" = 3 WHERE \"IsCompleted\" = 1",
        "UPDATE \"SubTasks\" SET \"Status\" = 3 WHERE \"IsCompleted\" = 1",
    };
    foreach (var sql in migrations)
        try { db.Database.ExecuteSqlRaw(sql); } catch { /* columna ya existe */ }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
