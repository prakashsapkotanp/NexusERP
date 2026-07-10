import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { TodoService, TodoItem } from '../../services/todo';

@Component({
  selector: 'app-todo-list',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule],
  templateUrl: './todo-list.html',
  styleUrl: './todo-list.css'
})
export class TodoListComponent implements OnInit {
  todos: TodoItem[] = [];
  search = '';
  priority = '';
  isCompleted: boolean | null = null;

  constructor(private todoService: TodoService) {}

  ngOnInit(): void {
    this.loadTodos();
  }

  loadTodos(): void {
    this.todoService.getTodos(this.search, this.priority, this.isCompleted ?? undefined)
      .subscribe({
        next: (data) => this.todos = data,
        error: (err) => console.error('Error loading todos', err)
      });
  }

  onFilterChange(): void {
    this.loadTodos();
  }

  clearFilters(): void {
    this.search = '';
    this.priority = '';
    this.isCompleted = null;
    this.loadTodos();
  }

  toggleComplete(todo: TodoItem): void {
    if (todo.id) {
      const updated = { ...todo, isCompleted: !todo.isCompleted };
      this.todoService.updateTodo(todo.id, updated).subscribe({
        next: () => this.loadTodos(),
        error: (err) => console.error('Error toggling todo status', err)
      });
    }
  }

  deleteTodo(id: number): void {
    if (confirm('Are you sure you want to delete this todo item?')) {
      this.todoService.deleteTodo(id).subscribe({
        next: () => this.loadTodos(),
        error: (err) => console.error('Error deleting todo item', err)
      });
    }
  }
}
