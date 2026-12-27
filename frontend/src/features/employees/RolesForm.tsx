import { Stack, Typography } from '@mui/material';
import {
  useMutation,
  useQuery,
  useQueryClient,
  type UseMutationResult,
} from '@tanstack/react-query';
import { useState } from 'react';
import { RolePicker } from '@/features/employees/EmployeeFields';
import {
  listRoleOptions,
  setRoles,
  type EmployeeDetail,
  type RoleOption,
} from '@/features/employees/employeesApi';
import { SaveButton } from '@/features/employees/SaveButton';
import { SaveError } from '@/features/employees/SaveError';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';

function useRoleOptions(): RoleOption[] {
  return useQuery({ queryKey: ['role-options'], queryFn: listRoleOptions }).data ?? [];
}

function useSaveRole(
  person: EmployeeDetail,
  selected: string[],
): UseMutationResult<unknown, Error, void> {
  const queries = useQueryClient();
  return useMutation({
    mutationFn: () => setRoles(person, selected),
    onSuccess: () => queries.invalidateQueries(),
  });
}

export function RolesForm(props: {
  person: EmployeeDetail;
  onReload: () => void;
}): React.JSX.Element {
  const [selected, setSelected] = useState(props.person.roleIds);
  const roles = useRoleOptions();
  const save = useSaveRole(props.person, selected);
  return (
    <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
      {save.isError && <SaveError error={save.error} onReload={props.onReload} />}
      <RolePicker
        selected={selected}
        held={props.person.roleIds}
        roles={roles}
        onChange={setSelected}
      />
      <Typography variant="body2" color="text.secondary">
        {EmployeeMessages.roleChangeNote}
      </Typography>
      <SaveButton
        label={EmployeeMessages.saveRoles}
        isDisabled={selected.length !== 1}
        isPending={save.isPending}
        onClick={() => {
          save.mutate();
        }}
      />
    </Stack>
  );
}
