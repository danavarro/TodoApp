using Microsoft.EntityFrameworkCore;
using TodoApp.Data;
using TodoApp.Models;

namespace TodoApp.Services;

public class TodoService(AppDbContext db)
{
    public async Task<List<TodoItem>> GetAllAsync(string? category = null, bool? completed = null)
    {
        var query = db.TodoItems.AsQueryable();

        if (!string.IsNullOrEmpty(category) && category != "Todas")
            query = query.Where(t => t.Category == category);

        if (completed.HasValue)
            query = query.Where(t => t.IsCompleted == completed.Value);

        return await query.OrderByDescending(t => t.CreatedAt).ToListAsync();
    }

    public async Task<List<string>> GetCategoriesAsync()
    {
        var categories = await db.TodoItems.Select(t => t.Category).Distinct().ToListAsync();
        return categories.Order().ToList();
    }

    public async Task<TodoItem> CreateAsync(TodoItem item)
    {
        db.TodoItems.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    public async Task UpdateAsync(TodoItem item)
    {
        db.TodoItems.Update(item);
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var item = await db.TodoItems.FindAsync(id);
        if (item is not null)
        {
            db.TodoItems.Remove(item);
            await db.SaveChangesAsync();
        }
    }

    public async Task ToggleCompletedAsync(int id)
    {
        var item = await db.TodoItems.FindAsync(id);
        if (item is not null)
        {
            item.IsCompleted = !item.IsCompleted;
            await db.SaveChangesAsync();
        }
    }
}
