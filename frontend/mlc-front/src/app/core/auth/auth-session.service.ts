import { Injectable, signal, WritableSignal } from '@angular/core';

import { AuthenticatedSession, AuthResponse, JwtPayload } from './auth.models';

/**
 * Keeps the browser session in sync with local storage and exposes it as an
 * Angular signal for guards and pages.
 */
@Injectable({ providedIn: 'root' })
export class AuthSessionService {
  private static readonly accessTokenKey: string = 'mlc.access_token';
  private static readonly refreshTokenKey: string = 'mlc.refresh_token';

  private readonly sessionSignal: WritableSignal<AuthenticatedSession | null> =
    signal<AuthenticatedSession | null>(this.readSessionFromStorage());

  public readonly session = this.sessionSignal.asReadonly();

  public signIn(response: AuthResponse): boolean {
    if (response.accessToken === null || response.accessToken.trim().length === 0) {
      this.clear();
      return false;
    }

    localStorage.setItem(AuthSessionService.accessTokenKey, response.accessToken);

    if (response.refreshToken !== null && response.refreshToken.trim().length > 0) {
      localStorage.setItem(AuthSessionService.refreshTokenKey, response.refreshToken);
    }

    const session: AuthenticatedSession | null = this.createSessionFromToken(response.accessToken);
    this.sessionSignal.set(session);
    return session !== null;
  }

  public clear(): void {
    localStorage.removeItem(AuthSessionService.accessTokenKey);
    localStorage.removeItem(AuthSessionService.refreshTokenKey);
    this.sessionSignal.set(null);
  }

  public getAccessToken(): string | null {
    return localStorage.getItem(AuthSessionService.accessTokenKey);
  }

  public getRefreshToken(): string | null {
    return localStorage.getItem(AuthSessionService.refreshTokenKey);
  }

  private readSessionFromStorage(): AuthenticatedSession | null {
    const accessToken: string | null = this.getAccessToken();
    return accessToken === null ? null : this.createSessionFromToken(accessToken);
  }

  /**
   * Decodes only the local display/session claims. The APIs still validate the
   * signature and lifetime before accepting any privileged request.
   */
  private createSessionFromToken(accessToken: string): AuthenticatedSession | null {
    const payload: JwtPayload | null = this.parseJwtPayload(accessToken);
    if (payload === null) {
      return null;
    }

    if (typeof payload.exp === 'number' && payload.exp <= Math.floor(Date.now() / 1000)) {
      return null;
    }

    if (typeof payload.email !== 'string' || payload.email.trim().length === 0) {
      return null;
    }

    return {
      accessToken,
      email: payload.email,
      roles: this.readRoles(payload),
    };
  }

  private parseJwtPayload(accessToken: string): JwtPayload | null {
    const tokenParts: string[] = accessToken.split('.');
    if (tokenParts.length < 2) {
      return null;
    }

    try {
      const base64: string = tokenParts[1].replace(/-/g, '+').replace(/_/g, '/');
      const paddedBase64: string = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), '=');
      const payloadJson: string = atob(paddedBase64);
      return JSON.parse(payloadJson) as JwtPayload;
    } catch {
      return null;
    }
  }

  private readRoles(payload: JwtPayload): string[] {
    const roleClaim: string | string[] | undefined =
      payload.role ?? payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];

    if (typeof roleClaim === 'string') {
      return roleClaim.trim().length > 0 ? [roleClaim] : [];
    }

    if (Array.isArray(roleClaim)) {
      return roleClaim.filter((role: string): boolean => role.trim().length > 0);
    }

    return [];
  }
}
