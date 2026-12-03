import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DatePipe, DecimalPipe } from '@angular/common';
import { CinemaService } from '../../services/cinema.service';
import { UserBooking } from '../../models/cinema.models';

@Component({
  selector: 'app-my-bookings',
  imports: [RouterLink, DatePipe, DecimalPipe],
  templateUrl: './my-bookings.html',
  styleUrl: './my-bookings.css'
})
export class MyBookings implements OnInit {
  private readonly cinemaService = inject(CinemaService);

  readonly bookings = signal<UserBooking[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.cinemaService.getMyBookings().subscribe({
      next: (data) => {
        this.bookings.set(data);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('No se pudo cargar tu historial de entradas.');
        this.loading.set(false);
      }
    });
  }

  isPastSession(startTime: string | null): boolean {
    if (!startTime) return false;
    return new Date(startTime) < new Date();
  }
}