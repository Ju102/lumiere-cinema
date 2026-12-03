export interface Movie {
    id: string;
    title: string;
    synopsis: string;
    durationMinutes: number;
    genre: string;
    posterUrl: string;
}

export interface CreateMovieRequest {
    title: string;
    synopsis: string;
    durationMinutes: number;
    genre: string;
    posterUrl?: string;
}

export interface Session {
    id: string;
    movieId: string;
    startTime: string;
    roomName: string;
    price: number;
    availableSeats: number;
}

export interface CreateSessionRequest {
    movieId: string;
    startTime: string;
    roomName: string;
    price: number;
    availableSeats: number;
}

export interface Booking {
    id: string;
    sessionId: string;
    customerEmail: string;
    quantity: number;
    bookingCode: string;
    createdAt: string;
}

export interface CreateBookingRequest {
    sessionId: string;
    customerEmail: string;
    quantity: number;
}

export interface UserBooking {
  id: string;
  bookingCode: string;
  quantity: number;
  createdAt: string;
  sessionStartTime: string | null;
  roomName: string;
  unitPrice: number;
  totalPrice: number;
  movieId: string | null;
  movieTitle: string;
  posterUrl: string | null;
}