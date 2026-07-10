import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { TodoService, TodoItem } from '../../services/todo';

@Component({
  selector: 'app-todo-edit',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule],
  templateUrl: './todo-edit.html',
  styleUrl: './todo-edit.css'
})
export class TodoEditComponent implements OnInit {
  id!: number;
  title = '';
  description = '';
  priority = 'Medium';
  isCompleted = false;
  dueDate = '';
  createdAt = '';
  errorMessage = '';

  constructor(
    private todoService: TodoService,
    private route: ActivatedRoute,
    private router: Router
  ) {}

  ngOnInit(): void {
    const idParam = this.route.snapshot.paramMap.get('id');
    if (idParam) {
      this.id = +idParam;
      this.loadTodo();
    } else {
      this.router.navigate(['/']);
    }
  }

  loadTodo(): void {
    this.todoService.getTodoById(this.id).subscribe({
      next: (todo) => {
        this.title = todo.title;
        this.description = todo.description;
        this.priority = todo.priority;
        this.isCompleted = todo.isCompleted;
        this.createdAt = todo.createdAt || '';
        if (todo.dueDate) {
          // Format date string to yyyy-MM-dd for HTML date input
          this.dueDate = new Date(todo.dueDate).toISOString().substring(0, 10);
        }
      },
      error: (err) => {
        console.error('Error loading todo', err);
        this.errorMessage = 'Could not load the task details.';
      }
    });
  }

  onSubmit(): void {
    if (!this.title.trim()) {
      this.errorMessage = 'Title is required.';
      return;
    }

    const updatedTodo: TodoItem = {
      id: this.id,
      title: this.title.trim(),
      description: this.description.trim(),
      priority: this.priority,
      isCompleted: this.isCompleted,
      createdAt: this.createdAt || undefined,
      dueDate: this.dueDate ? new Date(this.dueDate).toISOString() : undefined
    };

    this.todoService.updateTodo(this.id, updatedTodo).subscribe({
      next: () => {
        this.router.navigate(['/']);
      },
      error: (err) => {
        console.error('Error updating todo', err);
        this.errorMessage = err.error?.message || 'An error occurred while saving the task.';
      }
    });
  }
}
