import { Component, computed, inject, OnInit, Signal, signal, WritableSignal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

import { AuthSessionService } from '../../../../core/auth/auth-session.service';
import { ApiResult } from '../../../../core/auth/auth.models';
import { BusinessApiService } from '../../../../core/business/business-api.service';
import { Rmss, RmssFilter, RmssRequest } from '../../../../core/business/business.models';
import { WorkspaceSummaryService } from '../../workspace-summary.service';

interface RmssFilterForm {
  rmssId: FormControl<number | null>;
  name: FormControl<string>;
  supplier: FormControl<string>;
  activeOnly: FormControl<boolean>;
}

interface RmssForm {
  name: FormControl<string>;
  supplier: FormControl<string>;
  supplierPartCode: FormControl<string>;
  nir: FormControl<boolean>;
  idIon: FormControl<boolean>;
  cfoTest: FormControl<boolean>;
  maxCFO: FormControl<number>;
  inUse: FormControl<boolean>;
}

@Component({
  selector: 'app-specifications-page',
  imports: [ReactiveFormsModule],
  templateUrl: './specifications-page.html',
  styleUrl: './specifications-page.scss',
})
export class SpecificationsPage implements OnInit {
  private readonly authSessionService: AuthSessionService = inject(AuthSessionService);
  private readonly businessApiService: BusinessApiService = inject(BusinessApiService);
  private readonly router: Router = inject(Router);
  private readonly workspaceSummaryService: WorkspaceSummaryService =
    inject(WorkspaceSummaryService);

  protected readonly specifications: WritableSignal<Rmss[]> = signal([]);
  protected readonly message: WritableSignal<string | null> = signal(null);
  protected readonly messageKind: WritableSignal<'success' | 'danger'> = signal('success');
  protected readonly isBusy: WritableSignal<boolean> = signal(false);
  protected readonly editingRmssId: WritableSignal<number | null> = signal(null);

  protected readonly canAdmin: Signal<boolean> = computed((): boolean =>
    (this.authSessionService.session()?.roles ?? []).some(
      (role: string): boolean => role.toLowerCase() === 'admin',
    ),
  );

  protected readonly rmssFilterForm: FormGroup<RmssFilterForm> = new FormGroup<RmssFilterForm>({
    rmssId: new FormControl<number | null>(null),
    name: new FormControl<string>('', { nonNullable: true }),
    supplier: new FormControl<string>('', { nonNullable: true }),
    activeOnly: new FormControl<boolean>(true, { nonNullable: true }),
  });

  protected readonly rmssForm: FormGroup<RmssForm> = new FormGroup<RmssForm>({
    name: new FormControl<string>('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(50)],
    }),
    supplier: new FormControl<string>('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(50)],
    }),
    supplierPartCode: new FormControl<string>('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(50)],
    }),
    nir: new FormControl<boolean>(false, { nonNullable: true }),
    idIon: new FormControl<boolean>(false, { nonNullable: true }),
    cfoTest: new FormControl<boolean>(false, { nonNullable: true }),
    maxCFO: new FormControl<number>(0, {
      nonNullable: true,
      validators: [Validators.required, Validators.min(0)],
    }),
    inUse: new FormControl<boolean>(true, { nonNullable: true }),
  });

  public async ngOnInit(): Promise<void> {
    await this.loadSpecificationsAsync();
  }

  protected async applyRmssFilterAsync(): Promise<void> {
    await this.loadSpecificationsAsync('Specifications refreshed.');
  }

  protected editRmss(specification: Rmss): void {
    this.editingRmssId.set(specification.rmssId);
    this.rmssForm.setValue({
      name: specification.name,
      supplier: specification.supplier,
      supplierPartCode: specification.supplierPartCode,
      nir: specification.nir,
      idIon: specification.idIon,
      cfoTest: specification.cfOtest,
      maxCFO: specification.maxCFO ?? 0,
      inUse: specification.inUse,
    });
  }

  protected cancelRmssEdit(): void {
    this.editingRmssId.set(null);
    this.rmssForm.reset({
      name: '',
      supplier: '',
      supplierPartCode: '',
      nir: false,
      idIon: false,
      cfoTest: false,
      maxCFO: 0,
      inUse: true,
    });
  }

  protected async saveRmssAsync(): Promise<void> {
    this.rmssForm.markAllAsTouched();
    if (this.rmssForm.invalid) {
      return;
    }

    const accessToken: string | null = this.authSessionService.getAccessToken();
    if (accessToken === null) {
      await this.redirectToLoginAsync();
      return;
    }

    await this.runBusyAsync(async (): Promise<void> => {
      const request: RmssRequest = this.rmssRequestFromForm();
      const editId: number | null = this.editingRmssId();
      const result: ApiResult<void> =
        editId === null
          ? await this.businessApiService.createRmssAsync(accessToken, request)
          : await this.businessApiService.updateRmssAsync(accessToken, editId, request);

      if (result.ok) {
        this.cancelRmssEdit();
        await this.loadSpecificationsForTokenAsync(accessToken);
        await this.workspaceSummaryService.refreshCountsAsync(accessToken);
        this.setMessage(
          editId === null ? 'Specification created.' : 'Specification updated.',
          'success',
        );
      } else {
        this.setMessage(result.error ?? 'Unable to save specification.', 'danger');
      }
    });
  }

  protected async deleteRmssAsync(id: number): Promise<void> {
    const accessToken: string | null = this.authSessionService.getAccessToken();
    if (accessToken === null) {
      await this.redirectToLoginAsync();
      return;
    }

    await this.runBusyAsync(async (): Promise<void> => {
      const result: ApiResult<void> = await this.businessApiService.deleteRmssAsync(
        accessToken,
        id,
      );
      if (result.ok) {
        await this.loadSpecificationsForTokenAsync(accessToken);
        await this.workspaceSummaryService.refreshCountsAsync(accessToken);
        this.setMessage('Specification deleted.', 'success');
      } else {
        this.setMessage(result.error ?? 'Unable to delete specification.', 'danger');
      }
    });
  }

  protected async createBatchFromRmss(specification: Rmss): Promise<void> {
    await this.router.navigate(['/session/raw-material-batches'], {
      queryParams: {
        rmssId: specification.rmssId,
        nameFound: specification.name,
        supplierFound: specification.supplier,
        supplierPartCodeFound: specification.supplierPartCode,
        cfoFound: specification.maxCFO ?? 0,
      },
    });
  }

  private async loadSpecificationsAsync(successMessage: string | null = null): Promise<void> {
    const accessToken: string | null = this.authSessionService.getAccessToken();
    if (accessToken === null) {
      await this.redirectToLoginAsync();
      return;
    }

    await this.runBusyAsync(async (): Promise<void> => {
      await this.loadSpecificationsForTokenAsync(accessToken);
      if (successMessage !== null) {
        this.setMessage(successMessage, 'success');
      }
    });
  }

  private async loadSpecificationsForTokenAsync(accessToken: string): Promise<void> {
    const result: ApiResult<Rmss[]> = await this.businessApiService.getRmssAsync(
      accessToken,
      this.rmssFilter(),
    );

    if (result.ok && result.data !== null) {
      this.specifications.set(result.data);
    } else {
      this.setMessage(result.error ?? 'Unable to load specifications.', 'danger');
    }
  }

  private rmssFilter(): RmssFilter {
    return {
      rmssId: this.rmssFilterForm.controls.rmssId.value,
      name: this.trimOrNull(this.rmssFilterForm.controls.name.value),
      supplier: this.trimOrNull(this.rmssFilterForm.controls.supplier.value),
      inUse: this.rmssFilterForm.controls.activeOnly.value ? true : null,
    };
  }

  private rmssRequestFromForm(): RmssRequest {
    return {
      name: this.rmssForm.controls.name.value.trim(),
      supplier: this.rmssForm.controls.supplier.value.trim(),
      supplierPartCode: this.rmssForm.controls.supplierPartCode.value.trim(),
      nir: this.rmssForm.controls.nir.value,
      idIon: this.rmssForm.controls.idIon.value,
      cfoTest: this.rmssForm.controls.cfoTest.value,
      maxCFO: this.rmssForm.controls.maxCFO.value,
      inUse: this.rmssForm.controls.inUse.value,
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
