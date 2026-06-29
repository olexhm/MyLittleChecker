import { Component, inject, signal, WritableSignal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

import { AuthApiService } from '../../core/auth/auth-api.service';
import { AuthSessionService } from '../../core/auth/auth-session.service';
import { ApiResult, AuthResponse, LoginRequest } from '../../core/auth/auth.models';

interface LoginForm {
  email: FormControl<string>;
  password: FormControl<string>;
}

/**
 * Login form that authenticates against the auth API and initializes the local
 * session signal used by the guarded session page.
 */
@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule],
  templateUrl: './login-page.html',
  styleUrl: './login-page.scss',
})
export class LoginPageComponent {
  private readonly authApiService: AuthApiService = inject(AuthApiService);
  private readonly authSessionService: AuthSessionService = inject(AuthSessionService);
  private readonly router: Router = inject(Router);

  protected readonly isBusy: WritableSignal<boolean> = signal(false);
  protected readonly message: WritableSignal<string | null> = signal(null);

  protected readonly form: FormGroup<LoginForm> = new FormGroup<LoginForm>({
    email: new FormControl<string>('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email],
    }),
    password: new FormControl<string>('', {
      nonNullable: true,
      validators: [Validators.required],
    }),
  });

  protected async loginAsync(): Promise<void> {
    this.form.markAllAsTouched();

    if (this.form.invalid || this.isBusy()) {
      return;
    }

    this.isBusy.set(true);
    this.message.set(null);

    const request: LoginRequest = {
      email: this.form.controls.email.value.trim(),
      password: this.form.controls.password.value,
    };

    const result: ApiResult<AuthResponse> = await this.authApiService.loginAsync(request);
    if (result.ok && result.data !== null && this.authSessionService.signIn(result.data)) {
      await this.router.navigateByUrl('/session');
    } else {
      this.message.set(result.error ?? 'Login failed.');
    }

    this.isBusy.set(false);
  }
}
