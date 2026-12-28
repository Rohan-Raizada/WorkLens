import { useMutation, useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { useState } from 'react';
import {
  createEmployee,
  type Credential,
  type NewEmployee,
} from '@/features/employees/employeesApi';
import { emailProblem, nameProblem } from '@/shared/validation';

export interface EmployeeFormState {
  values: NewEmployee;
  change: (patch: Partial<NewEmployee>) => void;
  canCreate: boolean;
  creation: UseMutationResult<Credential, Error, void>;
}

/** Today in the browser's time zone, as the date input writes it. */
const today = (): string => new Date().toLocaleDateString('en-CA');

const isComplete = (values: NewEmployee): boolean =>
  [values.firstName, values.lastName, values.email, values.joiningDate].every(
    (value) => value.trim() !== '',
  ) &&
  values.roleIds.length > 0 &&
  [nameProblem(values.firstName), nameProblem(values.lastName), emailProblem(values.email)].every(
    (problem) => problem === null,
  );

export function useEmployeeForm(): EmployeeFormState {
  const [values, setValues] = useState<NewEmployee>(() => ({
    firstName: '',
    lastName: '',
    email: '',
    joiningDate: today(),
    roleIds: [],
    officeId: null,
  }));
  const queries = useQueryClient();
  const creation = useMutation({
    mutationFn: () => createEmployee(values),
    onSuccess: () => queries.invalidateQueries(),
  });
  return {
    values,
    change: (patch) => {
      setValues((current) => ({ ...current, ...patch }));
    },
    canCreate: isComplete(values),
    creation,
  };
}
