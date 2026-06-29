import { Component, inject, OnInit, signal, WritableSignal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';

import { AuthSessionService } from '../../../../core/auth/auth-session.service';
import { ApiResult } from '../../../../core/auth/auth.models';
import { BusinessApiService } from '../../../../core/business/business-api.service';
import { OldRmss, RmssFilter } from '../../../../core/business/business.models';

interface RmssArchiveFilterForm {
  rmssId: FormControl<number | null>;
  name: FormControl<string>;
  supplier: FormControl<string>;
}

@Component({
  selector: 'app-archived-specifications-page',
  imports: [ReactiveFormsModule],
  templateUrl: './archived-specifications-page.html',
  styleUrl: './archived-specifications-page.scss',
})
export class ArchivedSpecificationsPage implements OnInit {
  private readonly authSessionService: AuthSessionService = inject(AuthSessionService);
  private readonly businessApiService: BusinessApiService = inject(BusinessApiService);
  private readonly router: Router = inject(Router);

  protected readonly archivedSpecifications: WritableSignal<OldRmss[]> = signal([]);
  protected readonly message: WritableSignal<string | null> = signal(null);
  protected readonly messageKind: WritableSignal<'success' | 'danger'> = signal('success');
  protected readonly isBusy: WritableSignal<boolean> = signal(false);

  protected readonly archiveFilterForm: FormGroup<RmssArchiveFilterForm> =
    new FormGroup<RmssArchiveFilterForm>({
      rmssId: new FormControl<number | null>(null),
      name: new FormControl<string>('', { nonNullable: true }),
      supplier: new FormControl<string>('', { nonNullable: true }),
    });

  public async ngOnInit(): Promise<void> {
    await this.loadArchiveAsync();
  }

  protected async applyArchiveFilterAsync(): Promise<void> {
    await this.loadArchiveAsync('Archive refreshed.');
  }

  private async loadArchiveAsync(successMessage: string | null = null): Promise<void> {
    const accessToken: string | null = this.authSessionService.getAccessToken();
    if (accessToken === null) {
      await this.redirectToLoginAsync();
      return;
    }

    await this.runBusyAsync(async (): Promise<void> => {
      const result: ApiResult<OldRmss[]> = await this.businessApiService.getOldRmssAsync(
        accessToken,
        this.archiveFilter(),
      );

      if (result.ok && result.data !== null) {
        this.archivedSpecifications.set(result.data);
        if (successMessage !== null) {
          this.setMessage(successMessage, 'success');
        }
      } else {
        this.setMessage(result.error ?? 'Unable to load archived specifications.', 'danger');
      }
    });
  }

  private archiveFilter(): RmssFilter {
    return {
      rmssId: this.archiveFilterForm.controls.rmssId.value,
      name: this.trimOrNull(this.archiveFilterForm.controls.name.value),
      supplier: this.trimOrNull(this.archiveFilterForm.controls.supplier.value),
    };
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

  private trimOrNull(value: string): string | null {
    const trimmed: string = value.trim();
    return trimmed.length === 0 ? null : trimmed;
  }

  private async redirectToLoginAsync(): Promise<void> {
    await this.router.navigateByUrl('/login');
  }
}
