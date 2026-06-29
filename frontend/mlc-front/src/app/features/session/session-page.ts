import { Component, computed, inject, OnInit, Signal, signal, WritableSignal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

import { AuthApiService } from '../../core/auth/auth-api.service';
import { AuthSessionService } from '../../core/auth/auth-session.service';
import { ApiResult, AuthResponse, CurrentUserResponse } from '../../core/auth/auth.models';
import { BusinessApiService } from '../../core/business/business-api.service';
import { WorkspaceSummaryService } from './workspace-summary.service';

/**
 * Authenticated shell for the business workspace. Child routes own the
 * item-specific CRUD screens.
 */
@Component({
  selector: 'app-session-page',
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './session-page.html',
  styleUrl: './session-page.scss',
})
export class SessionPage implements OnInit {
  private readonly authApiService: AuthApiService = inject(AuthApiService);
  private readonly authSessionService: AuthSessionService = inject(AuthSessionService);
  private readonly businessApiService: BusinessApiService = inject(BusinessApiService);
  private readonly router: Router = inject(Router);
  private readonly workspaceSummaryService: WorkspaceSummaryService =
    inject(WorkspaceSummaryService);

  protected readonly session = this.authSessionService.session;
  protected readonly currentUser: WritableSignal<CurrentUserResponse | null> = signal(null);
  protected readonly specificationCount = this.workspaceSummaryService.specificationCount;
  protected readonly archivedSpecificationCount =
    this.workspaceSummaryService.archivedSpecificationCount;
  protected readonly batchCount = this.workspaceSummaryService.batchCount;
  protected readonly message: WritableSignal<string | null> = signal(null);
  protected readonly messageKind: WritableSignal<'success' | 'danger'> = signal('success');
  protected readonly isBusy: WritableSignal<boolean> = signal(false);

  protected readonly formattedRoles: Signal<string> = computed((): string => {
    const roles: string[] = this.session()?.roles ?? [];
    return roles.length === 0 ? 'No roles' : roles.join(', ');
  });

  public async ngOnInit(): Promise<void> {
    await this.loadShellAsync();
  }

  protected async refreshAsync(): Promise<void> {
    const refreshToken: string | null = this.authSessionService.getRefreshToken();
    if (refreshToken === null) {
      await this.signOutAsync();
      return;
    }

    await this.runBusyAsync(async (): Promise<void> => {
      const result: ApiResult<AuthResponse> = await this.authApiService.refreshAsync({
        refreshToken,
      });
      if (result.ok && result.data !== null && this.authSessionService.signIn(result.data)) {
        const accessToken: string | null = this.authSessionService.getAccessToken();
        if (accessToken !== null) {
          await this.loadShellDataAsync(accessToken);
        }
        this.setMessage('Session refreshed.', 'success');
      } else {
        this.authSessionService.clear();
        await this.redirectToLoginAsync();
      }
    });
  }

  protected async signOutAsync(): Promise<void> {
    const refreshToken: string | null = this.authSessionService.getRefreshToken();
    if (refreshToken !== null) {
      await this.authApiService.logoutAsync({ refreshToken });
    }

    this.authSessionService.clear();
    await this.redirectToLoginAsync();
  }

  private async loadShellAsync(): Promise<void> {
    const accessToken: string | null = this.authSessionService.getAccessToken();
    if (accessToken === null) {
      await this.redirectToLoginAsync();
      return;
    }

    await this.runBusyAsync(async (): Promise<void> => {
      await this.loadShellDataAsync(accessToken);
    });
  }

  private async loadShellDataAsync(accessToken: string): Promise<void> {
    const [userResult, countsLoaded] = await Promise.all([
      this.businessApiService.getCurrentUserAsync(accessToken),
      this.workspaceSummaryService.refreshCountsAsync(accessToken),
    ]);

    if (userResult.ok) {
      this.currentUser.set(userResult.data);
    }

    if (!countsLoaded) {
      this.setMessage('Some workspace counts could not be refreshed.', 'danger');
    }
  }

  private async runBusyAsync(action: () => Promise<void>): Promise<void> {
    if (this.isBusy()) {
      return;
    }

    this.isBusy.set(true);
    try {
      await action();
    } finally {
      this.isBusy.set(false);
    }
  }

  private setMessage(text: string, kind: 'success' | 'danger'): void {
    this.message.set(text);
    this.messageKind.set(kind);
  }

  private async redirectToLoginAsync(): Promise<void> {
    await this.router.navigateByUrl('/login');
  }
}
