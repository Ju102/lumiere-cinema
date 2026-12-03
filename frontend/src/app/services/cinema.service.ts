import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../environments/environment';
import { Observable } from 'rxjs';
import { Booking, CreateBookingRequest, CreateMovieRequest, CreateSessionRequest, Movie, Session, UserBooking } from '../models/cinema.models';

@Injectable({
  providedIn: 'root',
})
export class CinemaService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = environment.apiUrl;

  // Movies

  getMovies(search?: string): Observable<Movie[]> {
    let params = new HttpParams();
    if (search?.trim()) {
      params = params.set('search', search.trim());
    }

    return this.http.get<Movie[]>(`${this.apiUrl}/movies`, { params });
  }

  getMovieById(id: string): Observable<Movie> {
    return this.http.get<Movie>(`${this.apiUrl}/movies/${id}`);
  }

  createMovie(movie: CreateMovieRequest): Observable<Movie> {
    return this.http.post<Movie>(`${this.apiUrl}/movies`, movie);
  }

  uploadPoster(movieId: string, file: File): Observable<{ posterUrl: string }> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<{ posterUrl: string}>(`${this.apiUrl}/movies/${movieId}/poster`, formData);
  }

  // Sessions

  getSessionsByMovie(movieId: string): Observable<Session[]> {
    return this.http.get<Session[]>(`${this.apiUrl}/movies/${movieId}/sessions`);
  }

  createSession(session: CreateSessionRequest): Observable<Session> {
    return this.http.post<Session>(`${this.apiUrl}/sessions`, session);
  }

  // Bookings 
  createBooking(request: CreateBookingRequest): Observable<Booking> {
    return this.http.post<Booking>(`${this.apiUrl}/bookings`, request);
  }

  getBookingByCode(code: string): Observable<Booking> {
    return this.http.get<Booking>(`${this.apiUrl}/bookings/${code}`);
  }

  getMyBookings(): Observable<UserBooking[]> {
  return this.http.get<UserBooking[]>(`${this.apiUrl}/bookings/me`);
}
}
