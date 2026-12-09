import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { API_BASE_URL } from '../config/api-base-url';
import { AuthService } from './auth.service';

/**
 * Adds the bearer token to API requests. When the API rejects the token (expired, or the server's
 * signing key changed), the session is cleared and the player is sent back to the sign-in page.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const baseUrl = inject(API_BASE_URL).replace(/\/+$/, '');

  const isApiRequest = request.url === baseUrl || request.url.startsWith(`${baseUrl}/`);
  const isAuthRequest = request.url.startsWith(`${baseUrl}/auth/`);
  if (!isApiRequest) {
    return next(request);
  }

  const token = auth.token();
  const authorized = token
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authorized).pipe(
    catchError((error: unknown) => {
      // A 401 from login means wrong credentials, which the form reports itself.
      if (error instanceof HttpErrorResponse && error.status === 401 && !isAuthRequest) {
        auth.signOut();
        const returnUrl = router.url;
        void router.navigate(['/sign-in'], {
          queryParams: returnUrl && returnUrl !== '/' && !returnUrl.startsWith('/sign-in') ? { returnUrl } : {},
        });
      }
      return throwError(() => error);
    }),
  );
};
