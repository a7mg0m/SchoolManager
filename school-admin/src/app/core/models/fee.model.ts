import { ApiResponse } from './stage.model';

/**
 * Mirrors SchoolManager.Financial.Domain.FeeType.
 * Serialized by the API as its numeric value.
 */
export enum FeeType {
  Tuition = 0,
  Transportation = 1,
  Books = 2,
  Uniform = 3,
  Activity = 4,
  Registration = 5,
  Other = 6
}

/** Icon and colour of a fee type (lists, chips) */
export function feeTypeLook(type: FeeType): { icon: string; color: string } {
  switch (type) {
    case FeeType.Tuition: return { icon: 'pe-7s-study', color: '#059669' };
    case FeeType.Transportation: return { icon: 'pe-7s-car', color: '#2f80ed' };
    case FeeType.Books: return { icon: 'pe-7s-notebook', color: '#8957e5' };
    case FeeType.Uniform: return { icon: 'pe-7s-shopbag', color: '#e0457b' };
    case FeeType.Activity: return { icon: 'pe-7s-ball', color: '#f08c00' };
    case FeeType.Registration: return { icon: 'pe-7s-id', color: '#0fa5a5' };
    default: return { icon: 'pe-7s-cash', color: '#6c757d' };
  }
}

export const FEE_TYPES: { value: FeeType; key: string }[] = [
  { value: FeeType.Tuition, key: 'fees.types.tuition' },
  { value: FeeType.Transportation, key: 'fees.types.transportation' },
  { value: FeeType.Books, key: 'fees.types.books' },
  { value: FeeType.Uniform, key: 'fees.types.uniform' },
  { value: FeeType.Activity, key: 'fees.types.activity' },
  { value: FeeType.Registration, key: 'fees.types.registration' },
  { value: FeeType.Other, key: 'fees.types.other' }
];

/**
 * Fee Model (Financial service).
 * gradeId refers to a Grade in the Management service.
 */
export interface Fee {
  id: string;
  gradeId: string;
  /** null: saved before academic years (shown in every year) */
  academicYearId?: string | null;
  name: string;
  type: FeeType;
  amount: number;
  currency: string;
  isMandatory: boolean;
}

/** Body for POST /api/fee/create */
export interface CreateFeeRequest {
  gradeId: string;
  academicYearId: string;
  name: string;
  type: FeeType;
  amount: number;
  currency: string;
  isMandatory: boolean;
}

/**
 * Body for PUT /api/fee/update/{id}
 * Note: the grade of an existing fee cannot be changed by the API.
 */
export interface UpdateFeeRequest {
  /** Gives a fee saved before academic years its year (ignored when it has one) */
  academicYearId?: string | null;
  name: string;
  type: FeeType;
  amount: number;
  currency: string;
  isMandatory: boolean;
}

export type FeeListResponse = ApiResponse<Fee[]>;

export type FeeSingleResponse = ApiResponse<Fee>;
