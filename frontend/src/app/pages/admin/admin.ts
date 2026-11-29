import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { map, of, switchMap } from 'rxjs';
import { CinemaService } from '../../services/cinema.service';
import { Movie } from '../../models/cinema.models';

@Component({
  selector: 'app-admin',
  imports: [RouterLink],
  templateUrl: './admin.html',
  styleUrl: './admin.css'
})
export class Admin implements OnInit {
  private readonly cinemaService = inject(CinemaService);

  readonly movies = signal<Movie[]>([]);
  readonly loadingMovies = signal(true);

  // Formulario: Nueva película
  readonly title = signal('');
  readonly genre = signal('');
  readonly durationMinutes = signal(120);
  readonly synopsis = signal('');
  readonly selectedPoster = signal<File | null>(null);
  readonly creatingMovie = signal(false);
  readonly movieSuccess = signal<{ message: string; movieId: string } | null>(null);
  readonly movieError = signal<string | null>(null);

  // Formulario: Nueva sesión
  readonly sessionMovieId = signal('');
  readonly sessionStartTime = signal('');
  readonly sessionRoomName = signal('Sala 1');
  readonly sessionPrice = signal(8.5);
  readonly sessionSeats = signal(50);
  readonly creatingSession = signal(false);
  readonly sessionSuccess = signal<{ message: string; movieId: string } | null>(null);
  readonly sessionError = signal<string | null>(null);

  ngOnInit(): void {
    this.loadMovies();
  }

  private loadMovies(): void {
    this.loadingMovies.set(true);
    this.cinemaService.getMovies().subscribe({
      next: (data) => {
        this.movies.set(data);
        if (!this.sessionMovieId() && data.length > 0) {
          this.sessionMovieId.set(data[0].id);
        }
        this.loadingMovies.set(false);
      },
      error: () => {
        this.loadingMovies.set(false);
      }
    });
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;
    this.selectedPoster.set(file);
  }

  onCreateMovie(event: Event): void {
    event.preventDefault();
    const form = event.target as HTMLFormElement;

    this.creatingMovie.set(true);
    this.movieError.set(null);
    this.movieSuccess.set(null);

    const posterFile = this.selectedPoster();

    this.cinemaService
      .createMovie({
        title: this.title().trim(),
        genre: this.genre().trim(),
        durationMinutes: this.durationMinutes(),
        synopsis: this.synopsis().trim(),
        posterUrl: ''
      })
      .pipe(
        switchMap((createdMovie) => {
          if (!posterFile) {
            return of(createdMovie);
          }
          return this.cinemaService.uploadPoster(createdMovie.id, posterFile).pipe(
            map(({ posterUrl }) => ({ ...createdMovie, posterUrl }))
          );
        })
      )
      .subscribe({
        next: (movie) => {
          this.creatingMovie.set(false);
          this.movieSuccess.set({
            message: posterFile
              ? `Película "${movie.title}" creada y póster subido a Azure.`
              : `Película "${movie.title}" creada correctamente.`,
            movieId: movie.id
          });

          // Limpiar formulario y actualizar selector de sesiones
          this.title.set('');
          this.genre.set('');
          this.durationMinutes.set(120);
          this.synopsis.set('');
          this.selectedPoster.set(null);
          form.reset();

          this.sessionMovieId.set(movie.id);
          this.loadMovies();
        },
        error: (err: HttpErrorResponse) => {
          this.creatingMovie.set(false);
          this.movieError.set(
            typeof err.error === 'string'
              ? err.error
              : 'No se pudo guardar la película o subir el póster. Revisa los datos e inténtalo de nuevo.'
          );
        }
      });
  }

  onCreateSession(event: Event): void {
    event.preventDefault();
    if (!this.sessionMovieId() || !this.sessionStartTime()) return;

    this.creatingSession.set(true);
    this.sessionError.set(null);
    this.sessionSuccess.set(null);

    // Convierte la fecha local del selector a formato ISO UTC para MongoDB / .NET
    const utcStartTime = new Date(this.sessionStartTime()).toISOString();
    const targetMovieId = this.sessionMovieId();

    this.cinemaService
      .createSession({
        movieId: targetMovieId,
        startTime: utcStartTime,
        roomName: this.sessionRoomName().trim(),
        price: this.sessionPrice(),
        availableSeats: this.sessionSeats()
      })
      .subscribe({
        next: (session) => {
          this.creatingSession.set(false);
          this.sessionSuccess.set({
            message: `Sesión creada en ${session.roomName} con ${session.availableSeats} plazas.`,
            movieId: targetMovieId
          });
          this.sessionStartTime.set('');
        },
        error: (err: HttpErrorResponse) => {
          this.creatingSession.set(false);
          this.sessionError.set(
            typeof err.error === 'string'
              ? err.error
              : 'No se pudo crear la sesión. Revisa la fecha, precio y aforo.'
          );
        }
      });
  }

  updateText(target: { set: (v: string) => void }, event: Event): void {
    target.set((event.target as HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement).value);
  }

  updateNumber(target: { set: (v: number) => void }, event: Event): void {
    const value = Number((event.target as HTMLInputElement).value);
    target.set(Number.isNaN(value) ? 0 : value);
  }
}