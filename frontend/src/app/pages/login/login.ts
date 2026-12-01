import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-login',
  imports: [],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly mode = signal<'login' | 'register'>('login');
  readonly name = signal('');
  readonly email = signal('');
  readonly password = signal('');
  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);

  switchMode(nextMode: 'login' | 'register'): void {
    this.mode.set(nextMode);
    this.error.set(null);
  }

  updateField(target: { set: (v: string) => void }, event: Event): void {
    target.set((event.target as HTMLInputElement).value);
  }

  onSubmit(event: Event): void {
    event.preventDefault();
    this.submitting.set(true);
    this.error.set(null);

    const request$ =
      this.mode() === 'login'
        ? this.authService.login({
            email: this.email().trim(),
            password: this.password()
          })
        : this.authService.register({
            name: this.name().trim(),
            email: this.email().trim(),
            password: this.password()
          });

    request$.subscribe({
      next: (auth) => {
        this.submitting.set(false);
        this.router.navigate([auth.role === 'admin' ? '/admin' : '/']);
      },
      error: (err: HttpErrorResponse) => {
        this.submitting.set(false);
        this.error.set(
          typeof err.error === 'string'
            ? err.error
            : 'No se pudo completar la operación. Revisa tus credenciales.'
        );
      }
    });
  }
}
