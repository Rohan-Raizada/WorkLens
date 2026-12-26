import { Paper, Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { getEmployee, type EmployeeDetail } from '@/features/employees/employeesApi';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';
import { ProfileMessages } from '@/shared/constants/profileMessages';

const rowsOf = (person: EmployeeDetail): [string, string][] => [
  [ProfileMessages.code, person.employeeCode],
  [ProfileMessages.email, person.email],
  [ProfileMessages.roles, person.roles.join(', ')],
  [ProfileMessages.joined, person.joiningDate],
  [ProfileMessages.status, person.isActive ? EmployeeMessages.active : EmployeeMessages.inactive],
];

/** One account for somebody who may look but not change. */
export function EmployeeSummaryPage({ employeeId }: { employeeId: string }): React.JSX.Element {
  const person = useQuery({
    queryKey: ['employee', employeeId],
    queryFn: () => getEmployee(employeeId),
  });
  if (person.isError) return <LoadFailed onRetry={() => void person.refetch()} />;
  if (person.data === undefined) return <FullPageSpinner />;
  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        {person.data.displayName}
      </Typography>
      <Paper variant="outlined" sx={{ p: 3 }}>
        {rowsOf(person.data).map(([label, value]) => (
          <Stack key={label} direction="row" spacing={2}>
            <Typography variant="subtitle2" sx={{ width: 140 }}>
              {label}
            </Typography>
            <Typography>{value}</Typography>
          </Stack>
        ))}
      </Paper>
    </Stack>
  );
}
