export interface Player {
  readonly id: string;
  readonly name: string;
  readonly email: string;
}

export interface AuthSession {
  readonly token: string;
  readonly expiresAt: string;
  readonly player: Player;
}

export interface LoginRequest {
  readonly email: string;
  readonly password: string;
}

export interface RegisterRequest {
  readonly name: string;
  readonly email: string;
  readonly password: string;
}

/** Mirrors AuthRules on the API so the form can reject obviously invalid input before sending it. */
export const AUTH_RULES = {
  nameMaxLength: 100,
  emailMaxLength: 254,
  passwordMinLength: 8,
  passwordMaxLength: 128,
} as const;
