import { Routes } from '@angular/router';
import { TodoListComponent } from './pages/todo-list/todo-list';
import { TodoAddComponent } from './pages/todo-add/todo-add';
import { TodoEditComponent } from './pages/todo-edit/todo-edit';
import { TodoStatsComponent } from './pages/todo-stats/todo-stats';

export const routes: Routes = [
  { path: '', component: TodoListComponent },
  { path: 'add', component: TodoAddComponent },
  { path: 'edit/:id', component: TodoEditComponent },
  { path: 'stats', component: TodoStatsComponent },
  { path: '**', redirectTo: '' }
];
