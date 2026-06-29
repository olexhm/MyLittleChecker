export interface Rmss {
  rmssId: number;
  name: string;
  supplier: string;
  supplierPartCode: string;
  nir: boolean;
  idIon: boolean;
  cfOtest: boolean;
  maxCFO: number | null;
  vRMSS: number;
  inUse: boolean;
}

export interface OldRmss {
  idGraveyard: number;
  originRMSSId: number;
  name: string;
  supplier: string;
  supplierPartCode: string;
  nir: boolean;
  idIon: boolean;
  cfOtest: boolean;
  maxCFO: number | null;
  vRMSS: number;
  inUse: boolean;
}

export interface RmssRequest {
  name: string;
  supplier: string;
  supplierPartCode: string;
  nir: boolean;
  idIon: boolean;
  cfoTest: boolean;
  maxCFO: number;
  inUse: boolean;
}

export interface RawMatBatch {
  batchId: number;
  nameFound: string;
  supplierFound: string;
  supplierPartCodeFound: string;
  nirOK: boolean | null;
  idIonOK: boolean | null;
  cfoFound: number | null;
  statusForLiberation: boolean;
  rmssId: number;
  vRMSSused: number;
  stock: number;
}

export interface RawMatBatchRequest {
  rmssId: number;
  nameFound: string;
  supplierFound: string;
  supplierPartCodeFound: string;
  nirOK: boolean | null;
  idIonOK: boolean | null;
  cfoFound: number | null;
}

export interface RmssFilter {
  rmssId?: number | null;
  name?: string | null;
  supplier?: string | null;
  supplierPartCode?: string | null;
  inUse?: boolean | null;
}

export interface RawMatBatchFilter {
  batchId?: number | null;
  rmssId?: number | null;
  nameFound?: string | null;
  supplierFound?: string | null;
  statusForLibetation?: boolean | null;
  minStock?: number | null;
  maxStock?: number | null;
}
