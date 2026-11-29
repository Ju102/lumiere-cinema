import { Routes } from '@angular/router';
import { MovieList } from './pages/movie-list/movie-list';
import { MovieDetail } from './pages/movie-detail/movie-detail';
import { Admin } from './pages/admin/admin';

export const routes: Routes = [
  { path: '', component: MovieList },
  { path: 'movies/:id', component: MovieDetail },
  { path: 'admin', component: Admin },
  { path: '**', redirectTo: '' }
];