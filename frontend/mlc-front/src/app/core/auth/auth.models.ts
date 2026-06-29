export interface LoginRequest {
  email: string;
  password: string;
}

export interface RefreshTokenRequest {
  refreshToken: string;
}

export interface LogoutRequest {
  refreshToken: string;
}

export interface AuthResponse {
  userId: string;
  email: string;
  accessToken: string | null;
  expiresAtUtc: string | null;
  refreshToken: string | null;
  refreshTokenExpiresAtUtc: string | null;
}

export interface CurrentUserResponse {
  userId: string;
  email: string;
  roles: string[];
}

export interface AuthenticatedSession {
  accessToken: string;
  email: string;
  roles: string[];
}

/**
 * Shared result envelope so components can handle success and API/client errors
 * without duplicating try/catch blocks.
 */
export interface ApiResult<T> {
  ok: boolean;
  data: T | null;
  error: string | null;
}

/**
 * Minimal JWT payload shape decoded by the frontend for display and routing.
 */
export interface JwtPayload {
  sub?: string;
  email?: string;
  exp?: number;
  role?: string | string[];
  'http://schemas.microsoft.com/ws/2008/06/identity/claims/role'?: string | string[];
}
