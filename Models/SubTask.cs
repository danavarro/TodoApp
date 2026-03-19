namespace TodoApp.Models;

public class SubTask
{
    public int Id { get; set; }
    public int TodoItemId { get; set; }
    public string Title { get; set; } = string.Empty;
    public TodoStatus Status { get; set; } = TodoStatus.New;
    public int SortOrder { get; set; }
    public TodoItem TodoItem { get; set; } = null!;

    public bool IsCompleted { get; set; }
}
