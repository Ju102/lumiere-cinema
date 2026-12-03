import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { forkJoin } from 'rxjs';
import { CinemaService } from '../../services/cinema.service';
import { Booking, Movie, Session } from '../../models/cinema.models';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-movie-detail',
  imports: [RouterLink, DatePipe, DecimalPipe],
  templateUrl: './movie-detail.html',
  styleUrl: './movie-detail.css'
})
export class MovieDetail implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly cinemaService = inject(CinemaService);

  readonly movie = signal<Movie | null>(null);
  readonly sessions = signal<Session[]>([]);
  readonly loading = signal(true);
  readonly loadError = signal<string | null>(null);
  readonly authService = inject(AuthService);

  readonly selectedSession = signal<Session | null>(null);
  readonly customerEmail = signal(this.authService.currentUser()?.email ?? '');
  readonly quantity = signal(1);
  readonly submitting = signal(false);
  readonly bookingError = signal<string | null>(null);
  readonly confirmedBooking = signal<Booking | null>(null);

  readonly maxSeats = computed(() => {
    const session = this.selectedSession();
    return session ? Math.min(10, session.availableSeats) : 1;
  });

  readonly totalPrice = computed(() => {
    const session = this.selectedSession();
    return session ? session.price * this.quantity() : 0;
  });

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.loadError.set('ID de película no válido.');
      this.loading.set(false);
      return;
    }

    this.loadData(id);
  }

  private loadData(movieId: string): void {
    this.loading.set(true);
    this.loadError.set(null);

    forkJoin({
      movie: this.cinemaService.getMovieById(movieId),
      sessions: this.cinemaService.getSessionsByMovie(movieId)
    }).subscribe({
      next: ({ movie, sessions }) => {
        this.movie.set(movie);
        this.sessions.set(sessions);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.loadError.set(
          err.status === 404
            ? 'La película solicitada no existe.'
            : 'No se pudo cargar la ficha de la película.'
        );
        this.loading.set(false);
      }
    });
  }

  selectSession(session: Session): void {
    if (session.availableSeats <= 0) return;

    this.selectedSession.set(session);
    this.bookingError.set(null);
    this.confirmedBooking.set(null);

    if (this.quantity() > Math.min(10, session.availableSeats)) {
      this.quantity.set(1);
    }
  }

  onEmailInput(event: Event): void {
    this.customerEmail.set((event.target as HTMLInputElement).value);
  }

  onQuantityInput(event: Event): void {
    const parsed = Number((event.target as HTMLInputElement).value);
    this.quantity.set(Number.isNaN(parsed) ? 1 : parsed);
  }

  onBookingSubmit(event: Event): void {
    event.preventDefault();
    const session = this.selectedSession();
    if (!session) return;

    this.submitting.set(true);
    this.bookingError.set(null);

    this.cinemaService
      .createBooking({
        sessionId: session.id,
        customerEmail: this.customerEmail().trim(),
        quantity: this.quantity()
      })
      .subscribe({
        next: (booking) => {
          this.confirmedBooking.set(booking);
          this.submitting.set(false);
          this.refreshSessions(session.movieId, session.id);
        },
        error: (err: HttpErrorResponse) => {
          this.submitting.set(false);

          if (err.status === 409) {
            this.bookingError.set(
              typeof err.error === 'string'
                ? err.error
                : 'No quedan suficientes entradas disponibles para esta sesión.'
            );
            this.refreshSessions(session.movieId, session.id);
          } else if (err.status === 400) {
            this.bookingError.set(
              typeof err.error === 'string'
                ? err.error
                : 'Revisa los datos del formulario (email válido y entre 1 y 10 entradas).'
            );
          } else {
            this.bookingError.set('Error inesperado al procesar la reserva. Inténtalo de nuevo.');
          }
        }
      });
  }

  private refreshSessions(movieId: string, currentSessionId: string): void {
    this.cinemaService.getSessionsByMovie(movieId).subscribe({
      next: (updatedSessions) => {
        this.sessions.set(updatedSessions);
        const updatedCurrent = updatedSessions.find((s) => s.id === currentSessionId) ?? null;
        this.selectedSession.set(
          updatedCurrent && updatedCurrent.availableSeats > 0 ? updatedCurrent : null
        );
      }
    });
  }
}