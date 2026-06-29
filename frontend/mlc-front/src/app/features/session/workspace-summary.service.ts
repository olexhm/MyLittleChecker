import { inject, Injectable, signal, Signal, WritableSignal } from '@angular/core';

import { ApiResult } from '../../core/auth/auth.models';
import { BusinessApiService } from '../../core/business/business-api.service';

@Injectable({ providedIn: 'root' })
export class WorkspaceSummaryService {
  private readonly businessApiService: BusinessApiService = inject(BusinessApiService);

  private readonly specificationCountSignal: WritableSignal<number> = signal(0);
  private readonly archivedSpecificationCountSignal: WritableSignal<number> = signal(0);
  private readonly batchCountSignal: WritableSignal<number> = signal(0);

  public readonly specificationCount: Signal<number> = this.specificationCountSignal.asReadonly();
  public readonly archivedSpecificationCount: Signal<number> =
    this.archivedSpecificationCountSignal.asReadonly();
  public readonly batchCount: Signal<number> = this.batchCountSignal.asReadonly();

  public async refreshCountsAsync(accessToken: string): Promise<boolean> {
    const [rmssResult, oldRmssResult, batchResult] = await Promise.all([
      this.businessApiService.getRmssAsync(accessToken, { inUse: true }),
      this.businessApiService.getOldRmssAsync(accessToken),
      this.businessApiService.getRawMatBatchesAsync(accessToken),
    ]);

    this.updateCount(rmssResult, this.specificationCountSignal);
    this.updateCount(oldRmssResult, this.archivedSpecificationCountSignal);
    this.updateCount(batchResult, this.batchCountSignal);

    return rmssResult.ok && oldRmssResult.ok && batchResult.ok;
  }

  private updateCount<T>(result: ApiResult<T[]>, countSignal: WritableSignal<number>): void {
    if (result.ok && result.data !== null) {
      countSignal.set(result.data.length);
    }
  }
}
