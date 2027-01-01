import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';
import type { LeaveTypeMessages } from '@/shared/constants/referenceMessages';

export type Behavior = keyof typeof LeaveTypeMessages.behaviors;

export interface LeaveTypeFlags {
  requiresApproval: boolean;
  deductsFromBalance: boolean;
  allowHalfDay: boolean;
  allowNegativeBalance: boolean;
}

export interface LeaveTypeValues extends LeaveTypeFlags {
  code: string;
  name: string;
  behavior: Behavior;
  reasonRequiredAfterDays: number | null;
  carryForwardDays: number;
}

export interface LeaveTypeInput extends LeaveTypeValues {
  annualEntitlementDays: number | null;
  effectiveFromYear: number;
}

export interface LeaveType extends LeaveTypeValues {
  id: string;
  entitlements: { fromYear: number; days: number }[];
  isActive: boolean;
  version: string;
}

const typePath = (id: string): string => `${ApiRoutes.LeaveTypes}/${encodeURIComponent(id)}`;

export const listLeaveTypes = (): Promise<LeaveType[]> => apiRequest(ApiRoutes.LeaveTypes);

export const saveLeaveType = (type: LeaveType | null, input: LeaveTypeInput): Promise<LeaveType> =>
  type === null
    ? apiRequest(ApiRoutes.LeaveTypes, { method: 'POST', body: input })
    : apiRequest(typePath(type.id), { method: 'PUT', body: input, ifMatch: type.version });

export const setLeaveTypeActive = (type: LeaveType, isActive: boolean): Promise<LeaveType> =>
  apiRequest(`${typePath(type.id)}/${isActive ? 'activate' : 'deactivate'}`, {
    method: 'POST',
    ifMatch: type.version,
  });
