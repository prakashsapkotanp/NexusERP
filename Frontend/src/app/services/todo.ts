import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface TodoItem {
  id?: number;
  title: string;
  description: string;
  isCompleted: boolean;
  createdAt?: string;
  priority: string;
  dueDate?: string;
}

export interface TodoStats {
  totalCount: number;
  completedCount: number;
  pendingCount: number;
  completionRate: number;
  highPriorityCount: number;
  overdueCount: number;
}

@Injectable({
  providedIn: 'root'
})
export class TodoService {
  private apiUrl = 'http://localhost:5200/api/todo';

  constructor(private http: HttpClient) {}

  getTodos(search?: string, priority?: string, isCompleted?: boolean): Observable<TodoItem[]> {
    let params = new HttpParams();
    if (search) {
      params = params.set('search', search);
    }
    if (priority) {
      params = params.set('priority', priority);
    }
    if (isCompleted !== undefined && isCompleted !== null) {
      params = params.set('isCompleted', isCompleted.toString());
    }
    return this.http.get<TodoItem[]>(this.apiUrl, { params });
  }

  getTodoById(id: number): Observable<TodoItem> {
    return this.http.get<TodoItem>(`${this.apiUrl}/${id}`);
  }

  getStats(): Observable<TodoStats> {
    return this.http.get<TodoStats>(`${this.apiUrl}/stats`);
  }

  createTodo(todo: TodoItem): Observable<TodoItem> {
    return this.http.post<TodoItem>(this.apiUrl, todo);
  }

  updateTodo(id: number, todo: TodoItem): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/${id}`, todo);
  }

  deleteTodo(id: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }
}
