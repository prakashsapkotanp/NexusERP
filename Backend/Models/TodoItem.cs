using System;

namespace Backend.Models
{
    public class TodoItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsCompleted { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string Priority { get; set; } = "Medium"; // Low, Medium, High
        public DateTime? DueDate { get; set; }
    }

    public class TodoStats
    {
        public int TotalCount { get; set; }
        public int CompletedCount { get; set; }
        public int PendingCount { get; set; }
        public double CompletionRate { get; set; }
        public int HighPriorityCount { get; set; }
        public int OverdueCount { get; set; }
    }
}
