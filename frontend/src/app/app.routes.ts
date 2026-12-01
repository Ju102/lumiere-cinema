import { Routes } from '@angular/router';
import { MovieList } from './pages/movie-list/movie-list';
import { MovieDetail } from './pages/movie-detail/movie-detail';
import { Admin } from './pages/admin/admin';
import { Login } from './pages/login/login';
import { adminGuard } from './guards/admin.guard';

export const routes: Routes = [
  { path: '', component: MovieList },
  { path: 'movies/:id', component: MovieDetail },
  { path: 'login', component: Login },
  { path: 'admin', component: Admin, canActivate: [adminGuard] },
  { path: '**', redirectTo: '' }
];