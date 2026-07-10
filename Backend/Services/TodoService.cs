using System;
using System.Collections.Generic;
using System.Linq;
using Backend.Models;

namespace Backend.Services
{
    public interface ITodoService
    {
        TodoStats GetStatistics(IEnumerable<TodoItem> items);
        IEnumerable<TodoItem> FilterAndSearch(IEnumerable<TodoItem> items, string? search, string? priority, bool? isCompleted);
        void Validate(TodoItem item);
    }

    public class TodoService : ITodoService
    {
        public TodoStats GetStatistics(IEnumerable<TodoItem> items)
        {
            var list = items.ToList();
            var total = list.Count;
            var completed = list.Count(i => i.IsCompleted);
            var pending = total - completed;
            var rate = total > 0 ? Math.Round((double)completed / total * 100, 2) : 0;
            var highPriority = list.Count(i => i.Priority.Equals("High", StringComparison.OrdinalIgnoreCase));
            var overdue = list.Count(i => !i.IsCompleted && i.DueDate.HasValue && i.DueDate.Value < DateTime.UtcNow);

            return new TodoStats
            {
                TotalCount = total,
                CompletedCount = completed,
                PendingCount = pending,
                CompletionRate = rate,
                HighPriorityCount = highPriority,
                OverdueCount = overdue
            };
        }

        public IEnumerable<TodoItem> FilterAndSearch(IEnumerable<TodoItem> items, string? search, string? priority, bool? isCompleted)
        {
            var query = items.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(i =>
                    i.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    i.Description.Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(priority))
            {
                query = query.Where(i => i.Priority.Equals(priority.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (isCompleted.HasValue)
            {
                query = query.Where(i => i.IsCompleted == isCompleted.Value);
            }

            return query.OrderByDescending(i => i.CreatedAt);
        }

        public void Validate(TodoItem item)
        {
            if (string.IsNullOrWhiteSpace(item.Title))
            {
                throw new ArgumentException("Title is required.");
            }

            if (item.Title.Length > 100)
            {
                throw new ArgumentException("Title cannot exceed 100 characters.");
            }

            var validPriorities = new[] { "Low", "Medium", "High" };
            if (!validPriorities.Contains(item.Priority, StringComparer.OrdinalIgnoreCase))
            {
                item.Priority = "Medium";
            }
        }
    }
}
