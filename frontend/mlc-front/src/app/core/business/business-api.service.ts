import { HttpClient, HttpErrorResponse, HttpHeaders, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import { ApiResult, CurrentUserResponse } from '../auth/auth.models';
import {
  OldRmss,
  RawMatBatch,
  RawMatBatchFilter,
  RawMatBatchRequest,
  Rmss,
  RmssFilter,
  RmssRequest,
} from './business.models';

type QueryValue = string | number | boolean | null | undefined;

/**
 * Typed client for business API calls routed through the frontend
 * `/business-api` proxy path.
 */
@Injectable({ providedIn: 'root' })
export class BusinessApiService {
  private readonly httpClient: HttpClient = inject(HttpClient);
  private readonly apiBaseUrl: string = '/business-api';

  public async getCurrentUserAsync(accessToken: string): Promise<ApiResult<CurrentUserResponse>> {
    try {
      const data: CurrentUserResponse = await firstValueFrom(
        this.httpClient.get<CurrentUserResponse>(this.url('users/me'), {
          headers: this.authHeaders(accessToken),
        }),
      );
      return { ok: true, data, error: null };
    } catch (error: unknown) {
      return { ok: false, data: null, error: this.extractError(error) };
    }
  }

  public async consumeRawMatBatchAsync(
    accessToken: string,
    batchId: number,
    quantity: number,
  ): Promise<ApiResult<void>> {
    const params: HttpParams = new HttpParams().set('Quantity', quantity);

    try {
      await firstValueFrom(
        this.httpClient.patch<void>(
          this.url(`RawMatBatch/Consume_RMB/${batchId}`),
          {},
          {
            headers: this.authHeaders(accessToken),
            params,
          },
        ),
      );
      return { ok: true, data: null, error: null };
    } catch (error: unknown) {
      console.log(error)
      const err = error as HttpErrorResponse;
      console.log(err.error.message);
      return { ok: false, data: null, error: err.error.message };
    }
  }

  public async getRmssAsync(
    accessToken: string,
    filter: RmssFilter = {},
  ): Promise<ApiResult<Rmss[]>> {
    try {
      const data: Rmss[] = await firstValueFrom(
        this.httpClient.get<Rmss[]>(this.url('RMSS/GetByFilter'), {
          headers: this.authHeaders(accessToken),
          params: this.toParams(filter),
        }),
      );
      return { ok: true, data, error: null };
    } catch (error: unknown) {
      return { ok: false, data: null, error: this.extractError(error) };
    }
  }

  public async getOldRmssAsync(
    accessToken: string,
    filter: RmssFilter = {},
  ): Promise<ApiResult<OldRmss[]>> {
    try {
      const data: OldRmss[] = await firstValueFrom(
        this.httpClient.get<OldRmss[]>(this.url('OldRMSS/GetByFilter'), {
          headers: this.authHeaders(accessToken),
          params: this.toParams(filter),
        }),
      );
      return { ok: true, data, error: null };
    } catch (error: unknown) {
      return { ok: false, data: null, error: this.extractError(error) };
    }
  }

  public async createRmssAsync(
    accessToken: string,
    request: RmssRequest,
  ): Promise<ApiResult<void>> {
    const formData: FormData = new FormData();
    formData.set('Name', request.name);
    formData.set('Supplier', request.supplier);
    formData.set('SupplierPartCode', request.supplierPartCode);
    formData.set('NIR', String(request.nir));
    formData.set('IdIon', String(request.idIon));
    formData.set('CFOtest', String(request.cfoTest));
    formData.set('MaxCFO', String(request.maxCFO));
    formData.set('inUse', String(request.inUse));

    try {
      await firstValueFrom(
        this.httpClient.post<void>(this.url('RMSS/Create_RMSS'), formData, {
          headers: this.authHeaders(accessToken),
        }),
      );
      return { ok: true, data: null, error: null };
    } catch (error: unknown) {
      return { ok: false, data: null, error: this.extractError(error) };
    }
  }

  public async updateRmssAsync(
    accessToken: string,
    id: number,
    request: RmssRequest,
  ): Promise<ApiResult<void>> {
    const params: HttpParams = this.toParams({
      Name: request.name,
      Supplier: request.supplier,
      SupplierPartCode: request.supplierPartCode,
      NIR: request.nir,
      IdIon: request.idIon,
      CFOtest: request.cfoTest,
      MaxCFO: request.maxCFO,
      inUse: request.inUse,
    });

    const body = {
      rmssId: id,
      name: request.name,
      supplier: request.supplier,
      supplierPartCode: request.supplierPartCode,
      nir: request.nir,
      idIon: request.idIon,
      cfOtest: request.cfoTest,
      maxCFO: request.maxCFO,
      inUse: request.inUse,
    };

    try {
      await firstValueFrom(
        this.httpClient.patch<void>(this.url(`RMSS/Update_RMSS/${id}`), body, {
          headers: this.authHeaders(accessToken),
          params,
        }),
      );
      return { ok: true, data: null, error: null };
    } catch (error: unknown) {
      return { ok: false, data: null, error: this.extractError(error) };
    }
  }

  public async deleteRmssAsync(accessToken: string, id: number): Promise<ApiResult<void>> {
    return await this.deleteAsync(accessToken, `RMSS/Delete_RMSS/${id}`);
  }

  public async getRawMatBatchesAsync(
    accessToken: string,
    filter: RawMatBatchFilter = {},
  ): Promise<ApiResult<RawMatBatch[]>> {
    try {
      const data: RawMatBatch[] = await firstValueFrom(
        this.httpClient.get<RawMatBatch[]>(this.url('RawMatBatch/GetByFilter'), {
          headers: this.authHeaders(accessToken),
          params: this.toParams(filter),
        }),
      );
      return { ok: true, data, error: null };
    } catch (error: unknown) {
      return { ok: false, data: null, error: this.extractError(error) };
    }
  }

  public async createRawMatBatchAsync(
    accessToken: string,
    request: RawMatBatchRequest,
  ): Promise<ApiResult<void>> {
    try {
      await firstValueFrom(
        this.httpClient.post<void>(this.url('RawMatBatch/Create_RMB'), null, {
          headers: this.authHeaders(accessToken),
          params: this.rawMatBatchParams(request),
        }),
      );
      return { ok: true, data: null, error: null };
    } catch (error: unknown) {
      return { ok: false, data: null, error: this.extractError(error) };
    }
  }

  public async updateRawMatBatchAsync(
    accessToken: string,
    id: number,
    request: RawMatBatchRequest,
  ): Promise<ApiResult<void>> {
    try {
      await firstValueFrom(
        this.httpClient.patch<void>(
          this.url(`RawMatBatch/Update_RMB/${id}`),
          {},
          {
            headers: this.authHeaders(accessToken),
            params: this.rawMatBatchParams(request),
          },
        ),
      );
      return { ok: true, data: null, error: null };
    } catch (error: unknown) {
      return { ok: false, data: null, error: this.extractError(error) };
    }
  }

  public async adjustRawMatBatchAsync(
    accessToken: string,
    batchId: number,
    newStock: number,
  ): Promise<ApiResult<void>> {
    try {
      await firstValueFrom(
        this.httpClient.patch<void>(
          this.url(`RawMatBatch/Adjust_RMB/${batchId}`),
          {},
          {
            headers: this.authHeaders(accessToken),
            params: new HttpParams().set('NewStock', newStock),
          },
        ),
      );
      return { ok: true, data: null, error: null };
    } catch (error: unknown) {
      return { ok: false, data: null, error: this.extractError(error) };
    }
  }

  public async deleteRawMatBatchAsync(accessToken: string, id: number): Promise<ApiResult<void>> {
    return await this.deleteAsync(accessToken, `RawMatBatch/Delete_RMB/${id}`);
  }

  private async deleteAsync(accessToken: string, path: string): Promise<ApiResult<void>> {
    try {
      await firstValueFrom(
        this.httpClient.delete<void>(this.url(path), {
          headers: this.authHeaders(accessToken),
        }),
      );
      return { ok: true, data: null, error: null };
    } catch (error: unknown) {
      return { ok: false, data: null, error: this.extractError(error) };
    }
  }

  private authHeaders(accessToken: string): HttpHeaders {
    return new HttpHeaders({
      Authorization: `Bearer ${accessToken}`,
    });
  }

  private url(path: string): string {
    return `${this.apiBaseUrl}/${path}`;
  }

  private rawMatBatchParams(request: RawMatBatchRequest): HttpParams {
    return this.toParams({
      RMSSId: request.rmssId,
      NameFound: request.nameFound,
      SupplierFound: request.supplierFound,
      SupplierPartCodeFound: request.supplierPartCodeFound,
      NirOK: request.nirOK,
      idIonOK: request.idIonOK,
      CFOFound: request.cfoFound,
    });
  }

  private toParams(values: object): HttpParams {
    let params: HttpParams = new HttpParams();

    for (const [key, value] of Object.entries(values) as Array<[string, QueryValue]>) {
      if (value !== null && value !== undefined && value !== '') {
        params = params.set(key, value);
      }
    }

    return params;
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
   * Narrows backend error payloads without assuming every failed request uses
   * the same response format.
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
