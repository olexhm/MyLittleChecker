import { Component, computed, inject, OnInit, Signal, signal, WritableSignal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, ParamMap, Router } from '@angular/router';

import { AuthSessionService } from '../../../../core/auth/auth-session.service';
import { ApiResult } from '../../../../core/auth/auth.models';
import { BusinessApiService } from '../../../../core/business/business-api.service';
import {
  RawMatBatch,
  RawMatBatchFilter,
  RawMatBatchRequest,
  Rmss,
} from '../../../../core/business/business.models';
import { WorkspaceSummaryService } from '../../workspace-summary.service';

interface ConsumeForm {
  batchId: FormControl<number>;
  quantity: FormControl<number>;
}

interface StockForm {
  batchId: FormControl<number>;
  newStock: FormControl<number>;
}

interface BatchFilterForm {
  nameFound: FormControl<string>;
  supplierFound: FormControl<string>;
  rmssId: FormControl<number | null>;
  liberatedOnly: FormControl<boolean>;
}

interface BatchForm {
  rmssId: FormControl<number | null>;
  nameFound: FormControl<string>;
  supplierFound: FormControl<string>;
  supplierPartCodeFound: FormControl<string>;
  nirOK: FormControl<boolean>;
  idIonOK: FormControl<boolean>;
  cfoFound: FormControl<number | null>;
}

@Component({
  selector: 'app-raw-material-batches-page',
  imports: [ReactiveFormsModule],
  templateUrl: './raw-material-batches-page.html',
  styleUrl: './raw-material-batches-page.scss',
})
export class RawMaterialBatchesPage implements OnInit {
  private readonly activatedRoute: ActivatedRoute = inject(ActivatedRoute);
  private readonly authSessionService: AuthSessionService = inject(AuthSessionService);
  private readonly businessApiService: BusinessApiService = inject(BusinessApiService);
  private readonly router: Router = inject(Router);
  private readonly workspaceSummaryService: WorkspaceSummaryService =
    inject(WorkspaceSummaryService);

  protected readonly specifications: WritableSignal<Rmss[]> = signal([]);
  protected readonly batches: WritableSignal<RawMatBatch[]> = signal([]);
  protected readonly message: WritableSignal<string | null> = signal(null);
  protected readonly messageKind: WritableSignal<'success' | 'danger'> = signal('success');
  protected readonly isBusy: WritableSignal<boolean> = signal(false);
  protected readonly editingBatchId: WritableSignal<number | null> = signal(null);

  protected readonly canAdmin: Signal<boolean> = computed((): boolean =>
    (this.authSessionService.session()?.roles ?? []).some(
      (role: string): boolean => role.toLowerCase() === 'admin',
    ),
  );

  protected readonly batchFilterForm: FormGroup<BatchFilterForm> = new FormGroup<BatchFilterForm>({
    nameFound: new FormControl<string>('', { nonNullable: true }),
    supplierFound: new FormControl<string>('', { nonNullable: true }),
    rmssId: new FormControl<number | null>(null),
    liberatedOnly: new FormControl<boolean>(false, { nonNullable: true }),
  });

  protected readonly batchForm: FormGroup<BatchForm> = new FormGroup<BatchForm>({
    rmssId: new FormControl<number | null>(null, {
      validators: [Validators.required, Validators.min(1)],
    }),
    nameFound: new FormControl<string>('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(50)],
    }),
    supplierFound: new FormControl<string>('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(50)],
    }),
    supplierPartCodeFound: new FormControl<string>('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(50)],
    }),
    nirOK: new FormControl<boolean>(false, { nonNullable: true }),
    idIonOK: new FormControl<boolean>(false, { nonNullable: true }),
    cfoFound: new FormControl<number | null>(null, { validators: [Validators.min(0)] }),
  });

  protected readonly consumeForm: FormGroup<ConsumeForm> = new FormGroup<ConsumeForm>({
    batchId: new FormControl<number>(1, {
      nonNullable: true,
      validators: [Validators.required, Validators.min(1)],
    }),
    quantity: new FormControl<number>(1, {
      nonNullable: true,
      validators: [Validators.required, Validators.min(1)],
    }),
  });

  protected readonly stockForm: FormGroup<StockForm> = new FormGroup<StockForm>({
    batchId: new FormControl<number>(1, {
      nonNullable: true,
      validators: [Validators.required, Validators.min(1)],
    }),
    newStock: new FormControl<number>(1, {
      nonNullable: true,
      validators: [Validators.required, Validators.min(1)],
    }),
  });

  public async ngOnInit(): Promise<void> {
    this.prefillBatchFromQueryParams(this.activatedRoute.snapshot.queryParamMap);
    await this.loadPageAsync();
  }

  protected async applyBatchFilterAsync(): Promise<void> {
    await this.loadBatchesAsync('Batches refreshed.');
  }

  protected editBatch(batch: RawMatBatch): void {
    this.editingBatchId.set(batch.batchId);
    this.batchForm.setValue({
      rmssId: batch.rmssId,
      nameFound: batch.nameFound,
      supplierFound: batch.supplierFound,
      supplierPartCodeFound: batch.supplierPartCodeFound,
      nirOK: batch.nirOK ?? false,
      idIonOK: batch.idIonOK ?? false,
      cfoFound: batch.cfoFound,
    });
  }

  protected cancelBatchEdit(): void {
    this.editingBatchId.set(null);
    this.batchForm.reset({
      rmssId: null,
      nameFound: '',
      supplierFound: '',
      supplierPartCodeFound: '',
      nirOK: false,
      idIonOK: false,
      cfoFound: null,
    });
  }

  protected async saveBatchAsync(): Promise<void> {
    this.batchForm.markAllAsTouched();
    if (this.batchForm.invalid || this.batchForm.controls.rmssId.value === null) {
      return;
    }

    const accessToken: string | null = this.authSessionService.getAccessToken();
    if (accessToken === null) {
      await this.redirectToLoginAsync();
      return;
    }

    await this.runBusyAsync(async (): Promise<void> => {
      const request: RawMatBatchRequest = this.batchRequestFromForm();
      const editId: number | null = this.editingBatchId();
      const result: ApiResult<void> =
        editId === null
          ? await this.businessApiService.createRawMatBatchAsync(accessToken, request)
          : await this.businessApiService.updateRawMatBatchAsync(accessToken, editId, request);

      if (result.ok) {
        this.cancelBatchEdit();
        await this.loadBatchesForTokenAsync(accessToken);
        await this.workspaceSummaryService.refreshCountsAsync(accessToken);
        this.setMessage(editId === null ? 'Batch created.' : 'Batch updated.', 'success');
      } else {
        this.setMessage(result.error ?? 'Unable to save batch.', 'danger');
      }
    });
  }

  protected async deleteBatchAsync(id: number): Promise<void> {
    const accessToken: string | null = this.authSessionService.getAccessToken();
    if (accessToken === null) {
      await this.redirectToLoginAsync();
      return;
    }

    await this.runBusyAsync(async (): Promise<void> => {
      const result: ApiResult<void> = await this.businessApiService.deleteRawMatBatchAsync(
        accessToken,
        id,
      );
      if (result.ok) {
        await this.loadBatchesForTokenAsync(accessToken);
        await this.workspaceSummaryService.refreshCountsAsync(accessToken);
        this.setMessage('Batch deleted.', 'success');
      } else {
        this.setMessage(result.error ?? 'Unable to delete batch.', 'danger');
      }
    });
  }

  protected pickBatchForStock(batch: RawMatBatch): void {
    this.stockForm.setValue({ batchId: batch.batchId, newStock: Math.max(1, batch.stock) });
    this.consumeForm.patchValue({ batchId: batch.batchId });
  }

  protected async adjustStockAsync(): Promise<void> {
    this.stockForm.markAllAsTouched();
    if (this.stockForm.invalid) {
      return;
    }

    const accessToken: string | null = this.authSessionService.getAccessToken();
    if (accessToken === null) {
      await this.redirectToLoginAsync();
      return;
    }

    await this.runBusyAsync(async (): Promise<void> => {
      const result: ApiResult<void> = await this.businessApiService.adjustRawMatBatchAsync(
        accessToken,
        this.stockForm.controls.batchId.value,
        this.stockForm.controls.newStock.value,
      );
      if (result.ok) {
        await this.loadBatchesForTokenAsync(accessToken);
        await this.workspaceSummaryService.refreshCountsAsync(accessToken);
        this.setMessage('Stock adjusted.', 'success');
      } else {
        this.setMessage(result.error ?? 'Unable to adjust stock.', 'danger');
      }
    });
  }

  protected async consumeRmbAsync(): Promise<void> {
    this.consumeForm.markAllAsTouched();
    if (this.consumeForm.invalid) {
      return;
    }

    const accessToken: string | null = this.authSessionService.getAccessToken();
    if (accessToken === null) {
      await this.redirectToLoginAsync();
      return;
    }

    await this.runBusyAsync(async (): Promise<void> => {
      const result: ApiResult<void> = await this.businessApiService.consumeRawMatBatchAsync(
        accessToken,
        this.consumeForm.controls.batchId.value,
        this.consumeForm.controls.quantity.value,
      );
      console.log(result);
      if (result.ok) {
        await this.loadBatchesForTokenAsync(accessToken);
        await this.workspaceSummaryService.refreshCountsAsync(accessToken);
        this.setMessage('Stock consumed.', 'success');
      } else {
        this.setMessage(result.error ?? 'Unable to consume stock.', 'danger');
      }
    });
  }

  private async loadPageAsync(): Promise<void> {
    const accessToken: string | null = this.authSessionService.getAccessToken();
    if (accessToken === null) {
      await this.redirectToLoginAsync();
      return;
    }

    await this.runBusyAsync(async (): Promise<void> => {
      await Promise.all([
        this.loadSpecificationsForTokenAsync(accessToken),
        this.loadBatchesForTokenAsync(accessToken),
      ]);
    });
  }

  private async loadBatchesAsync(successMessage: string | null = null): Promise<void> {
    const accessToken: string | null = this.authSessionService.getAccessToken();
    if (accessToken === null) {
      await this.redirectToLoginAsync();
      return;
    }

    await this.runBusyAsync(async (): Promise<void> => {
      await this.loadBatchesForTokenAsync(accessToken);
      if (successMessage !== null) {
        this.setMessage(successMessage, 'success');
      }
    });
  }

  private async loadSpecificationsForTokenAsync(accessToken: string): Promise<void> {
    const result: ApiResult<Rmss[]> = await this.businessApiService.getRmssAsync(accessToken, {
      inUse: true,
    });

    if (result.ok && result.data !== null) {
      this.specifications.set(result.data);
    } else {
      this.setMessage(result.error ?? 'Unable to load specifications.', 'danger');
    }
  }

  private async loadBatchesForTokenAsync(accessToken: string): Promise<void> {
    const result: ApiResult<RawMatBatch[]> = await this.businessApiService.getRawMatBatchesAsync(
      accessToken,
      this.batchFilter(),
    );
    if (result.ok && result.data !== null) {
      this.batches.set(result.data);
    } else {
      this.setMessage(result.error ?? 'Unable to load batches.', 'danger');
    }
  }

  private prefillBatchFromQueryParams(queryParams: ParamMap): void {
    const rmssId: number | null = this.numberFromQueryParam(queryParams, 'rmssId');
    if (rmssId === null) {
      return;
    }

    this.batchForm.patchValue({
      rmssId,
      nameFound: queryParams.get('nameFound') ?? '',
      supplierFound: queryParams.get('supplierFound') ?? '',
      supplierPartCodeFound: queryParams.get('supplierPartCodeFound') ?? '',
      nirOK: true,
      idIonOK: true,
      cfoFound: this.numberFromQueryParam(queryParams, 'cfoFound'),
    });
  }

  private batchFilter(): RawMatBatchFilter {
    return {
      nameFound: this.trimOrNull(this.batchFilterForm.controls.nameFound.value),
      supplierFound: this.trimOrNull(this.batchFilterForm.controls.supplierFound.value),
      rmssId: this.batchFilterForm.controls.rmssId.value,
      statusForLibetation: this.batchFilterForm.controls.liberatedOnly.value ? true : null,
    };
  }

  private batchRequestFromForm(): RawMatBatchRequest {
    return {
      rmssId: this.batchForm.controls.rmssId.value ?? 0,
      nameFound: this.batchForm.controls.nameFound.value.trim(),
      supplierFound: this.batchForm.controls.supplierFound.value.trim(),
      supplierPartCodeFound: this.batchForm.controls.supplierPartCodeFound.value.trim(),
      nirOK: this.batchForm.controls.nirOK.value,
      idIonOK: this.batchForm.controls.idIonOK.value,
      cfoFound: this.batchForm.controls.cfoFound.value,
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

  private numberFromQueryParam(queryParams: ParamMap, key: string): number | null {
    const value: string | null = queryParams.get(key);
    if (value === null || value.trim().length === 0) {
      return null;
    }

    const parsed: number = Number(value);
    return Number.isFinite(parsed) ? parsed : null;
  }

  private async redirectToLoginAsync(): Promise<void> {
    await this.router.navigateByUrl('/login');
  }
}
