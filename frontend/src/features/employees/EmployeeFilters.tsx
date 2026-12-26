import { Stack } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { listRoleOptions, listTeamOptions } from '@/features/employees/employeesApi';
import { FilterSelect } from '@/features/employees/FilterSelect';
import { SearchField } from '@/features/employees/SearchField';
import type { EmployeeFilterState } from '@/features/employees/useEmployeeFilters';
import { ProfileMessages } from '@/shared/constants/profileMessages';

const toOptions = (
  items: { id: string; name: string }[] | undefined,
): { value: string; label: string }[] => [
  { value: '', label: ProfileMessages.any },
  ...(items ?? []).map((item) => ({ value: item.id, label: item.name })),
];

const statusOptions = Object.entries(ProfileMessages.statuses).map(([value, label]) => ({
  value,
  label,
}));

function TeamAndRole({ state }: { state: EmployeeFilterState }): React.JSX.Element {
  const { filters, change } = state;
  const teams = useQuery({ queryKey: ['teamOptions'], queryFn: listTeamOptions });
  const roles = useQuery({ queryKey: ['roleOptions'], queryFn: listRoleOptions });
  return (
    <>
      <FilterSelect
        label={ProfileMessages.team}
        value={filters.teamId}
        options={toOptions(teams.data)}
        onChange={(teamId) => {
          change({ teamId });
        }}
      />
      <FilterSelect
        label={ProfileMessages.role}
        value={filters.roleId}
        options={toOptions(roles.data)}
        onChange={(roleId) => {
          change({ roleId });
        }}
      />
    </>
  );
}

export function EmployeeFilters({ state }: { state: EmployeeFilterState }): React.JSX.Element {
  const { filters, change } = state;
  return (
    <Stack direction="row" spacing={2} useFlexGap sx={{ flexWrap: 'wrap' }}>
      <SearchField
        value={filters.q}
        onSearch={(q) => {
          change({ q });
        }}
      />
      <TeamAndRole state={state} />
      <FilterSelect
        label={ProfileMessages.status}
        value={filters.status || 'ACTIVE'}
        options={statusOptions}
        onChange={(status) => {
          change({ status: status === 'ACTIVE' ? '' : status });
        }}
      />
    </Stack>
  );
}
