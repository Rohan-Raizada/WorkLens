import { useMutation, useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import {
  setManager,
  setRoles,
  updateEmployee,
  type EmployeeChanges,
  type EmployeeDetail,
} from '@/features/employees/employeesApi';
import { AppRoutes } from '@/shared/constants/appRoutes';

interface Choices {
  values: EmployeeChanges;
  roleIds: string[];
  managerId: string;
}

export interface EmployeeEdit extends Choices {
  change: (patch: Partial<EmployeeChanges>) => void;
  chooseRole: (roleIds: string[]) => void;
  chooseManager: (managerId: string) => void;
  save: UseMutationResult<void, Error, void>;
}

const isNewRole = (person: EmployeeDetail, roleIds: string[]): boolean =>
  roleIds.length === 1 && (person.roleIds.length !== 1 || person.roleIds[0] !== roleIds[0]);

/** Saves the details, then the role and manager if they changed, each on the latest version. */
async function saveAll(
  latest: { current: EmployeeDetail },
  { values, roleIds, managerId }: Choices,
): Promise<void> {
  latest.current = await updateEmployee(latest.current, values);
  if (isNewRole(latest.current, roleIds)) {
    latest.current = await setRoles(latest.current, roleIds);
  }
  if (managerId !== (latest.current.managerId ?? '')) {
    latest.current = await setManager(latest.current, managerId === '' ? null : managerId);
  }
}

function useSave(person: EmployeeDetail, choices: Choices): UseMutationResult<void, Error, void> {
  // Kept after a failure, so that trying again does not clash with the part already saved.
  const latest = useRef(person);
  const queries = useQueryClient();
  const navigate = useNavigate();
  return useMutation({
    mutationFn: async () => {
      await saveAll(latest, choices);
      await queries.invalidateQueries();
      await navigate(AppRoutes.Employees);
    },
  });
}

const detailsOf = (person: EmployeeDetail): EmployeeChanges => ({
  displayName: person.displayName,
  email: person.email,
  joiningDate: person.joiningDate,
  officeId: person.officeId,
});

export function useEmployeeEdit(person: EmployeeDetail): EmployeeEdit {
  const [values, setValues] = useState(() => detailsOf(person));
  const [roleIds, chooseRole] = useState(person.roleIds);
  const [managerId, chooseManager] = useState(person.managerId ?? '');
  const save = useSave(person, { values, roleIds, managerId });
  const change = (patch: Partial<EmployeeChanges>): void => {
    setValues((current) => ({ ...current, ...patch }));
  };
  return { values, roleIds, managerId, change, chooseRole, chooseManager, save };
}
