import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import {
  ApiResult,
  AuthResponse,
  CurrentUserResponse,
  LoginRequest,
  LogoutRequest,
  RefreshTokenRequest,
} from './auth.models';

/**
 * Typed client for the auth API endpoints exposed through the frontend `/api`
 * proxy path.
 */
@Injectable({ providedIn: 'root' })
export class AuthApiService {
  private readonly httpClient: HttpClient = inject(HttpClient);
  private readonly apiBaseUrl: string = '/api';

  public async loginAsync(request: LoginRequest): Promise<ApiResult<AuthResponse>> {
    return await this.postAuthAsync('auth/login', request);
  }

  public async refreshAsync(request: RefreshTokenRequest): Promise<ApiResult<AuthResponse>> {
    return await this.postAuthAsync('auth/refresh', request);
  }

  public async logoutAsync(request: LogoutRequest): Promise<ApiResult<void>> {
    try {
      await firstValueFrom(this.httpClient.post<void>(this.url('auth/logout'), request));
      return { ok: true, data: null, error: null };
    } catch (error: unknown) {
      return { ok: false, data: null, error: this.extractError(error) };
    }
  }

  public async getCurrentUserAsync(accessToken: string): Promise<ApiResult<CurrentUserResponse>> {
    const headers: HttpHeaders = new HttpHeaders({
      Authorization: `Bearer ${accessToken}`,
    });

    try {
      const data: CurrentUserResponse = await firstValueFrom(
        this.httpClient.get<CurrentUserResponse>(this.url('users/me'), { headers }),
      );
      return { ok: true, data, error: null };
    } catch (error: unknown) {
      return { ok: false, data: null, error: this.extractError(error) };
    }
  }

  private async postAuthAsync<TRequest extends object>(
    path: string,
    request: TRequest,
  ): Promise<ApiResult<AuthResponse>> {
    try {
      const data: AuthResponse = await firstValueFrom(
        this.httpClient.post<AuthResponse>(this.url(path), request),
      );
      return { ok: true, data, error: null };
    } catch (error: unknown) {
      return { ok: false, data: null, error: this.extractError(error) };
    }
  }

  private url(path: string): string {
    return `${this.apiBaseUrl}/${path}`;
  }

  private extractError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (this.hasErrorMessage(error.error)) {
        return error.error.error;
      }

      if (typeof error.error === 'string' && error.error.trim().length > 0) {
        return error.error;
      }

      return `Request failed with status code ${error.status}.`;
    }

    return error instanceof Error ? `Network error: ${error.message}` : 'Network error.';
  }

  /**
   * Keeps API error parsing defensive because backend errors may be JSON,
   * plaintext, empty responses, or browser/network exceptions.
   */
  private hasErrorMessage(value: unknown): value is { error: string } {
    return (
      typeof value === 'object' &&
      value !== null &&
      'error' in value &&
      typeof (value as { error: unknown }).error === 'string'
    );
  }
}
