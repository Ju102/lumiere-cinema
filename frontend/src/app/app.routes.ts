import { Routes } from '@angular/router';
import { MovieList } from './pages/movie-list/movie-list';
import { MovieDetail } from './pages/movie-detail/movie-detail';
import { Admin } from './pages/admin/admin';
import { Login } from './pages/login/login';
import { MyBookings } from './pages/my-bookings/my-bookings';
import { adminGuard } from './guards/admin.guard';
import { authGuard } from './guards/auth.guard';

export const routes: Routes = [
  { path: '', component: MovieList },
  { path: 'movies/:id', component: MovieDetail },
  { path: 'login', component: Login },
  { path: 'my-bookings', component: MyBookings, canActivate: [authGuard] },
  { path: 'admin', component: Admin, canActivate: [adminGuard] },
  { path: '**', redirectTo: '' }
];