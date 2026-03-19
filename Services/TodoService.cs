using Microsoft.EntityFrameworkCore;
using System.Text;
using TodoApp.Data;
using TodoApp.Models;

namespace TodoApp.Services;

public class TodoService(AppDbContext db)
{
    public async Task<List<TodoItem>> GetAllAsync(string? category = null, bool? completed = null, string? search = null, string sort = "fecha")
    {
        var query = db.TodoItems.Include(t => t.SubTasks.OrderBy(s => s.SortOrder)).AsQueryable();

        if (!string.IsNullOrEmpty(category) && category != "Todas")
            query = query.Where(t => t.Category == category);

        if (completed.HasValue)
            query = query.Where(t => completed.Value ? t.Status == TodoStatus.Done : t.Status != TodoStatus.Done);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(t => t.Title.Contains(search) || (t.Description != null && t.Description.Contains(search)));

        query = sort switch
        {
            "prioridad"   => query.OrderByDescending(t => t.Priority).ThenBy(t => t.SortOrder),
            "titulo"      => query.OrderBy(t => t.Title),
            "vencimiento" => query.OrderBy(t => t.DueDate == null).ThenBy(t => t.DueDate),
            _             => query.OrderBy(t => t.SortOrder).ThenByDescending(t => t.CreatedAt)
        };

        return await query.ToListAsync();
    }

    public async Task<List<string>> GetCategoriesAsync()
    {
        var categories = await db.TodoItems.Select(t => t.Category).Distinct().ToListAsync();
        return categories.Order().ToList();
    }

    public async Task<TodoItem> CreateAsync(TodoItem item)
    {
        item.SortOrder = await db.TodoItems.AnyAsync() ? await db.TodoItems.MaxAsync(t => t.SortOrder) + 1 : 0;
        item.IsCompleted = item.Status == TodoStatus.Done;
        db.TodoItems.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    public async Task UpdateAsync(TodoItem item)
    {
        item.IsCompleted = item.Status == TodoStatus.Done;
        db.TodoItems.Update(item);
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var item = await db.TodoItems.FindAsync(id);
        if (item is not null) { db.TodoItems.Remove(item); await db.SaveChangesAsync(); }
    }

    public async Task CycleStatusAsync(int id)
    {
        var item = await db.TodoItems.FindAsync(id);
        if (item is not null)
        {
            item.Status = item.Status switch
            {
                TodoStatus.New        => TodoStatus.InProgress,
                TodoStatus.InProgress => TodoStatus.Waiting,
                TodoStatus.Waiting    => TodoStatus.Done,
                _                     => TodoStatus.New
            };
            item.IsCompleted = item.Status == TodoStatus.Done;
            await db.SaveChangesAsync();
        }
    }

    public async Task UpdateOrderAsync(List<int> ids)
    {
        var items = await db.TodoItems.Where(t => ids.Contains(t.Id)).ToListAsync();
        for (int i = 0; i < ids.Count; i++)
        {
            var item = items.FirstOrDefault(t => t.Id == ids[i]);
            if (item is not null) item.SortOrder = i;
        }
        await db.SaveChangesAsync();
    }

    // SubTasks
    public async Task<SubTask> AddSubTaskAsync(int todoId, string title)
    {
        var maxOrder = await db.SubTasks.Where(s => s.TodoItemId == todoId).AnyAsync()
            ? await db.SubTasks.Where(s => s.TodoItemId == todoId).MaxAsync(s => s.SortOrder) + 1 : 0;
        var sub = new SubTask { TodoItemId = todoId, Title = title, SortOrder = maxOrder };
        db.SubTasks.Add(sub);
        await db.SaveChangesAsync();
        return sub;
    }

    public async Task CycleSubTaskStatusAsync(int subTaskId)
    {
        var sub = await db.SubTasks.FindAsync(subTaskId);
        if (sub is not null)
        {
            sub.Status = sub.Status switch
            {
                TodoStatus.New        => TodoStatus.InProgress,
                TodoStatus.InProgress => TodoStatus.Waiting,
                TodoStatus.Waiting    => TodoStatus.Done,
                _                     => TodoStatus.New
            };
            sub.IsCompleted = sub.Status == TodoStatus.Done;
            await db.SaveChangesAsync();
        }
    }

    public async Task DeleteSubTaskAsync(int subTaskId)
    {
        var sub = await db.SubTasks.FindAsync(subTaskId);
        if (sub is not null) { db.SubTasks.Remove(sub); await db.SaveChangesAsync(); }
    }

    public async Task UpdateSubTaskOrderAsync(List<int> ids)
    {
        var subs = await db.SubTasks.Where(s => ids.Contains(s.Id)).ToListAsync();
        for (int i = 0; i < ids.Count; i++)
        {
            var sub = subs.FirstOrDefault(s => s.Id == ids[i]);
            if (sub is not null) sub.SortOrder = i;
        }
        await db.SaveChangesAsync();
    }

    // Calendar
    public async Task<List<TodoItem>> GetTasksWithDueDatesAsync()
    {
        return await db.TodoItems
            .Where(t => t.DueDate.HasValue || t.ScheduledDate.HasValue)
            .OrderBy(t => t.DueDate ?? t.ScheduledDate)
            .ToListAsync();
    }

    // CSV Export
    public async Task<string> ExportToCsvAsync()
    {
        var items = await db.TodoItems.Include(t => t.SubTasks).OrderBy(t => t.SortOrder).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Id,Título,Descripción,Categoría,Prioridad,Estado,Fecha Creación,Fecha Límite,Fecha Ejecución,Subtareas");

        foreach (var item in items)
        {
            var subtasks = string.Join(" | ", item.SubTasks.Select(s => $"{s.Title}({s.Status})"));
            sb.AppendLine($"{item.Id}," +
                $"\"{item.Title.Replace("\"", "\"\"")}\"," +
                $"\"{(item.Description ?? "").Replace("\"", "\"\"")}\"," +
                $"\"{item.Category}\"," +
                $"{item.Priority}," +
                $"{item.Status}," +
                $"{item.CreatedAt:yyyy-MM-dd HH:mm}," +
                $"{(item.DueDate.HasValue ? item.DueDate.Value.ToString("yyyy-MM-dd") : "")}," +
                $"{(item.ScheduledDate.HasValue ? item.ScheduledDate.Value.ToString("yyyy-MM-dd") : "")}," +
                $"\"{subtasks}\"");
        }

        return sb.ToString();
    }
}
