import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { TodoService, TodoStats } from '../../services/todo';

@Component({
  selector: 'app-todo-stats',
  standalone: true,
  imports: [CommonModule, RouterModule],
  templateUrl: './todo-stats.html',
  styleUrl: './todo-stats.css'
})
export class TodoStatsComponent implements OnInit {
  stats?: TodoStats;

  constructor(private todoService: TodoService) {}

  ngOnInit(): void {
    this.loadStats();
  }

  loadStats(): void {
    this.todoService.getStats().subscribe({
      next: (data) => this.stats = data,
      error: (err) => console.error('Error loading stats', err)
    });
  }
}
