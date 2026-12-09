import { HttpErrorResponse } from '@angular/common/http';

export function authErrorMessage(error: unknown, mode: 'sign-in' | 'register'): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) {
      return 'Cannot reach the campaign API. Check that the backend is running, then try again.';
    }
    if (error.status === 401) {
      return 'That email and password do not match an account.';
    }
    if (error.status === 409) {
      return 'An account with this email already exists. Sign in instead.';
    }
    if (error.status === 400) {
      return 'Check your name, a valid email address, and a password of 8-128 characters.';
    }
  }

  return mode === 'register'
    ? 'Your account could not be created. Please try again.'
    : 'Sign-in failed. Please try again.';
}
