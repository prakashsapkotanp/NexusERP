import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { TodoService, TodoItem } from '../../services/todo';

@Component({
  selector: 'app-todo-add',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule],
  templateUrl: './todo-add.html',
  styleUrl: './todo-add.css'
})
export class TodoAddComponent {
  title = '';
  description = '';
  priority = 'Medium';
  dueDate = '';
  errorMessage = '';

  constructor(private todoService: TodoService, private router: Router) {}

  onSubmit(): void {
    if (!this.title.trim()) {
      this.errorMessage = 'Title is required.';
      return;
    }

    const newTodo: TodoItem = {
      title: this.title.trim(),
      description: this.description.trim(),
      priority: this.priority,
      isCompleted: false,
      dueDate: this.dueDate ? new Date(this.dueDate).toISOString() : undefined
    };

    this.todoService.createTodo(newTodo).subscribe({
      next: () => {
        this.router.navigate(['/']);
      },
      error: (err) => {
        console.error('Error creating todo', err);
        this.errorMessage = err.error?.message || 'An error occurred while creating the task.';
      }
    });
  }
}
