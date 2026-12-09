import { Component, DestroyRef, inject, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { finalize, Observable } from 'rxjs';
import { AUTH_RULES, AuthSession } from '../../models/auth';
import { AuthService } from '../../services/auth.service';
import { authErrorMessage } from '../../utils/auth-error-message';

type Mode = 'sign-in' | 'register';

@Component({
  selector: 'app-sign-in-form',
  imports: [FormsModule],
  templateUrl: './sign-in-form.html',
  styles: `:host { display: block; }`,
})
export class SignInForm {
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);

  /** Emits after a successful sign-in or registration. */
  readonly signedIn = output<AuthSession>();

  protected readonly rules = AUTH_RULES;
  protected readonly mode = signal<Mode>('sign-in');
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected name = '';
  protected email = '';
  protected password = '';

  protected setMode(mode: Mode): void {
    if (this.busy()) return;
    this.mode.set(mode);
    this.error.set('');
  }

  protected submit(): void {
    if (this.busy()) return;

    const mode = this.mode();
    const name = this.name.trim();
    const email = this.email.trim();
    const password = this.password;
    this.error.set('');

    if (mode === 'register' && (!name || name.length > this.rules.nameMaxLength)) {
      this.error.set(`Enter a name of 1-${this.rules.nameMaxLength} characters.`);
      return;
    }
    if (!email || password.length < this.rules.passwordMinLength
      || password.length > this.rules.passwordMaxLength) {
      this.error.set(
        `Enter your email and a password of ${this.rules.passwordMinLength}-${this.rules.passwordMaxLength} characters.`);
      return;
    }

    const request: Observable<AuthSession> = mode === 'register'
      ? this.auth.register({ name, email, password })
      : this.auth.login({ email, password });

    this.busy.set(true);
    request.pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.busy.set(false)),
    ).subscribe({
      next: (session) => {
        this.password = '';
        this.signedIn.emit(session);
      },
      error: (error: unknown) => this.error.set(authErrorMessage(error, mode)),
    });
  }
}
