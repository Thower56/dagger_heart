import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { API_BASE_URL } from '../config/api-base-url';
import { AuthSession, LoginRequest, RegisterRequest } from '../models/auth';

export const AUTH_STORAGE_KEY = 'daggerheart.session';

/**
 * Holds the signed-in player's session. The token is kept in localStorage so a refresh or an app
 * restart keeps the player signed in until the token expires.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL).replace(/\/+$/, '');
  private readonly session = signal<AuthSession | null>(readStoredSession());

  readonly player = computed(() => this.session()?.player ?? null);
  readonly isSignedIn = computed(() => this.session() !== null);

  /** The bearer token, or null when signed out or the token has expired. */
  token(): string | null {
    const session = this.session();
    if (session && isExpired(session)) {
      this.signOut();
      return null;
    }
    return session?.token ?? null;
  }

  login(request: LoginRequest): Observable<AuthSession> {
    return this.http.post<AuthSession>(`${this.baseUrl}/auth/login`, request)
      .pipe(tap((session) => this.store(session)));
  }

  register(request: RegisterRequest): Observable<AuthSession> {
    return this.http.post<AuthSession>(`${this.baseUrl}/auth/register`, request)
      .pipe(tap((session) => this.store(session)));
  }

  signOut(): void {
    this.session.set(null);
    try {
      localStorage.removeItem(AUTH_STORAGE_KEY);
    } catch {
      // Storage can be unavailable (private mode); the in-memory session is already cleared.
    }
  }

  private store(session: AuthSession): void {
    this.session.set(session);
    try {
      localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(session));
    } catch {
      // Without storage the player stays signed in until the page is reloaded.
    }
  }
}

function isExpired(session: AuthSession): boolean {
  const expiresAt = Date.parse(session.expiresAt);
  return Number.isNaN(expiresAt) || expiresAt <= Date.now();
}

function readStoredSession(): AuthSession | null {
  try {
    const raw = localStorage.getItem(AUTH_STORAGE_KEY);
    if (!raw) return null;
    const session = JSON.parse(raw) as Partial<AuthSession>;
    const valid = typeof session.token === 'string'
      && typeof session.expiresAt === 'string'
      && typeof session.player?.id === 'string'
      && typeof session.player?.name === 'string';
    if (!valid || isExpired(session as AuthSession)) {
      localStorage.removeItem(AUTH_STORAGE_KEY);
      return null;
    }
    return session as AuthSession;
  } catch {
    return null;
  }
}
