import { PersonAdd } from '@mui/icons-material';
import { Button, Stack, TablePagination, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { Link } from 'react-router';
import { listEmployees, PAGE_SIZE, type EmployeeSummary } from '@/features/employees/employeesApi';
import { EmployeesTable } from '@/features/employees/EmployeesTable';
import { ResetPasswordDialog } from '@/features/employees/ResetPasswordDialog';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';

function Heading(): React.JSX.Element {
  return (
    <Stack
      direction="row"
      spacing={2}
      sx={{ alignItems: 'center', justifyContent: 'space-between' }}
    >
      <Typography variant="h4" component="h1">
        {EmployeeMessages.title}
      </Typography>
      <Button
        component={Link}
        to={AppRoutes.EmployeeNew}
        variant="contained"
        startIcon={<PersonAdd />}
      >
        {EmployeeMessages.newEmployee}
      </Button>
    </Stack>
  );
}

function Pages(props: {
  total: number;
  page: number;
  onChange: (page: number) => void;
}): React.JSX.Element {
  return (
    <TablePagination
      component="div"
      count={props.total}
      page={props.page - 1}
      rowsPerPage={PAGE_SIZE}
      rowsPerPageOptions={[PAGE_SIZE]}
      onPageChange={(_event, index) => {
        props.onChange(index + 1);
      }}
    />
  );
}

export function EmployeesPage({ currentUserId }: { currentUserId: string }): React.JSX.Element {
  const [page, setPage] = useState(1);
  const people = useQuery({ queryKey: ['employees', page], queryFn: () => listEmployees(page) });
  const [resetting, setResetting] = useState<EmployeeSummary | null>(null);
  if (people.isError) return <LoadFailed onRetry={() => void people.refetch()} />;
  if (people.data === undefined) return <FullPageSpinner />;
  const close = (): void => {
    setResetting(null);
  };

  return (
    <Stack spacing={3}>
      <Heading />
      <EmployeesTable
        people={people.data.items}
        currentUserId={currentUserId}
        onReset={setResetting}
      />
      <Pages total={people.data.totalCount} page={page} onChange={setPage} />
      {resetting !== null && <ResetPasswordDialog person={resetting} onClose={close} />}
    </Stack>
  );
}
