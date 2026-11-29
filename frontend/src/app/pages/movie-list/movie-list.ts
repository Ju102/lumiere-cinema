import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CinemaService } from '../../services/cinema.service';
import { Movie } from '../../models/cinema.models';

@Component({
  selector: 'app-movie-list',
  imports: [RouterLink],
  templateUrl: './movie-list.html',
  styleUrl: './movie-list.css',
})
export class MovieList implements OnInit{
  private readonly cinemaService = inject(CinemaService);

  readonly movies = signal<Movie[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly searchTerm = signal('');

  ngOnInit(): void {
    this.loadMovies();
  }

  loadMovies(search?: string): void {
    this.loading.set(true);
    this.error.set(null);

    this.cinemaService.getMovies(search).subscribe({
      next: (data) => {
        this.movies.set(data);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Failed to load movies. Please try again later.');
        this.loading.set(false);
      }
    })
  }

  onSearchInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchTerm.set(value);
  }

  onSearchSubmit(event: Event): void {
    event.preventDefault();
    this.loadMovies(this.searchTerm());
  }

  clearSearch(): void {
    this.searchTerm.set('');
    this.loadMovies();
  }
}
