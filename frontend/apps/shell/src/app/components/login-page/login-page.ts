import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize, tap } from 'rxjs';
import { AuthEndpointsService } from '../../services/auth-endpoints.service';

@Component({
  selector: 'tt-shell-login-page',
  imports: [ReactiveFormsModule],
  templateUrl: './login-page.html',
  styleUrl: './login-page.scss',
})
export class LoginPage {
  private readonly auth = inject(AuthEndpointsService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });
  protected readonly pending = signal(false);
  protected readonly error = signal('');

  protected submit(): void {
    if (this.pending()) return;

    this.error.set('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.pending.set(true);
    this.auth.login(this.form.getRawValue()).pipe(
      tap(tokens => sessionStorage.setItem('triptrack.auth', JSON.stringify(tokens))),
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.pending.set(false)),
    ).subscribe({
      next: () => {
        this.form.reset();
        void this.router.navigateByUrl('/trips');
      },
      error: (error: unknown) => {
        const message = error instanceof HttpErrorResponse && error.status >= 400 && error.status < 500
          && typeof error.error === 'string' && error.error.trim();
        this.error.set(message || 'Nie udało się zalogować. Spróbuj ponownie.');
      },
    });
  }

  protected redirect(): void {
    this.router.navigateByUrl('/register');
  }
}
