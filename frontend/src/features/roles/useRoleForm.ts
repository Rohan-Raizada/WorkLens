import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useNavigate } from 'react-router';
import { saveRole, type RoleInput, type RoleTarget } from '@/features/roles/rolesApi';
import { errorCodeOf } from '@/shared/api/ApiError';
import { AppRoutes } from '@/shared/constants/appRoutes';

export const NAME_MIN = 3;
export const NAME_MAX = 50;
export const DESCRIPTION_MAX = 250;

export interface RoleFormState {
  values: RoleInput;
  change: (patch: Partial<RoleInput>) => void;
  submit: () => void;
  canSave: boolean;
  isSaving: boolean;
  errorCode: string | null;
}

const isComplete = (values: RoleInput, held: readonly string[], target: RoleTarget): boolean => {
  const length = values.name.trim().length;
  const grantable = target !== null || values.permissionCodes.every((code) => held.includes(code));
  return length >= NAME_MIN && length <= NAME_MAX && values.permissionCodes.length > 0 && grantable;
};

export function useRoleForm(
  initial: RoleInput,
  target: RoleTarget,
  held: readonly string[],
): RoleFormState {
  const [values, setValues] = useState(initial);
  const navigate = useNavigate();
  const queries = useQueryClient();
  const mutation = useMutation({
    mutationFn: () => saveRole(target, values),
    onSuccess: async () => {
      await queries.invalidateQueries();
      await navigate(AppRoutes.Roles);
    },
  });
  const isChanged = target === null || JSON.stringify(values) !== JSON.stringify(initial);
  return {
    values,
    change: (patch) => {
      setValues((current) => ({ ...current, ...patch }));
    },
    submit: () => {
      mutation.mutate();
    },
    canSave: isChanged && isComplete(values, held, target),
    isSaving: mutation.isPending,
    errorCode: mutation.isError ? errorCodeOf(mutation.error) : null,
  };
}
