import {Component, DestroyRef, inject, signal} from '@angular/core';
import {Router} from "@angular/router";
import {AuthEndpointsService} from "../../services/auth-endpoints.service";
import {FormBuilder, FormsModule, ReactiveFormsModule, Validators} from "@angular/forms";
import {finalize, tap} from "rxjs";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {HttpErrorResponse} from "@angular/common/http";

@Component({
  selector: 'tt-shell-register-page',
  imports: [
    FormsModule,
    ReactiveFormsModule
  ],
  templateUrl: './register-page.html',
  styleUrl: './register-page.scss',
})
export class RegisterPage {
  private readonly auth = inject(AuthEndpointsService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  public pending = signal(false)
  public error = signal('');

  protected readonly form = inject(FormBuilder).nonNullable.group({
    firstName: ['', Validators.required],
    lastName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
  })

  protected submit(): void {
    if (this.pending()) return;

    this.error.set('')
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.pending.set(true)
    this.auth.register(this.form.getRawValue()).pipe(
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
        this.error.set(message || 'Nie udało się zarejestrować. Spróbuj ponownie.');
      }
    })
  }
}
