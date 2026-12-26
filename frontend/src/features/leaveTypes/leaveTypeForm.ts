import type { Behavior, LeaveType, LeaveTypeInput } from '@/features/leaveTypes/leaveTypesApi';

export interface FieldsProps {
  values: LeaveTypeInput;
  change: (patch: Partial<LeaveTypeInput>) => void;
}

const NEW_TYPE = {
  code: '',
  name: '',
  behavior: 'Standard',
  requiresApproval: true,
  deductsFromBalance: true,
  allowHalfDay: true,
  allowNegativeBalance: false,
  reasonRequiredAfterDays: null,
  carryForwardDays: 0,
} as const;

/** The entitlement that applies now; later ones are not in force yet. */
export const currentDays = (type: LeaveType, year: number): number | null =>
  type.entitlements.filter((entry) => entry.fromYear <= year).at(-1)?.days ?? null;

const inputOf = (type: LeaveType, year: number): LeaveTypeInput => ({
  code: type.code,
  name: type.name,
  behavior: type.behavior,
  requiresApproval: type.requiresApproval,
  deductsFromBalance: type.deductsFromBalance,
  allowHalfDay: type.allowHalfDay,
  allowNegativeBalance: type.allowNegativeBalance,
  reasonRequiredAfterDays: type.reasonRequiredAfterDays,
  carryForwardDays: type.carryForwardDays,
  annualEntitlementDays: currentDays(type, year),
  effectiveFromYear: year,
});

export function initialLeaveType(type: LeaveType | null): LeaveTypeInput {
  const year = new Date().getFullYear();
  if (type !== null) return inputOf(type, year);
  return { ...NEW_TYPE, annualEntitlementDays: null, effectiveFromYear: year };
}

/** What a behaviour forces on the other settings. */
export function behaviorPatch(behavior: Behavior): Partial<LeaveTypeInput> {
  if (behavior === 'Informational') {
    return { behavior, requiresApproval: false, deductsFromBalance: false };
  }
  if (behavior === 'CompOff') {
    return { behavior, deductsFromBalance: true, annualEntitlementDays: null };
  }
  return { behavior };
}

export const isValidLeaveType = (values: LeaveTypeInput): boolean =>
  /^[A-Z][A-Z0-9_]{1,39}$/.test(values.code) && values.name.trim().length > 1;
