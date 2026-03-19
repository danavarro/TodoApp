namespace TodoApp.Models;

public enum Priority { Baja, Media, Alta }
public enum TodoStatus { New, InProgress, Waiting, Done }

public class TodoItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TodoStatus Status { get; set; } = TodoStatus.New;
    public string Category { get; set; } = "General";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DueDate { get; set; }
    public DateTime? ScheduledDate { get; set; }
    public Priority Priority { get; set; } = Priority.Media;
    public int SortOrder { get; set; }
    public List<SubTask> SubTasks { get; set; } = [];

    public bool IsCompleted { get; set; }
}
