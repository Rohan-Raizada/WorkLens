import { PersonAdd, UploadFile } from '@mui/icons-material';
import { Alert, Button, Stack, TablePagination, Typography } from '@mui/material';
import { keepPreviousData, useQuery, type UseQueryResult } from '@tanstack/react-query';
import { useState } from 'react';
import { Link } from 'react-router';
import {
  listEmployees,
  PAGE_SIZE,
  type EmployeePage,
  type EmployeeSummary,
} from '@/features/employees/employeesApi';
import { EmployeeFilters } from '@/features/employees/EmployeeFilters';
import { EmployeesTable } from '@/features/employees/EmployeesTable';
import { ResetPasswordDialog } from '@/features/employees/ResetPasswordDialog';
import {
  useEmployeeFilters,
  type EmployeeFilterState,
} from '@/features/employees/useEmployeeFilters';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';
import { ProfileMessages } from '@/shared/constants/profileMessages';

interface ResultsProps {
  currentUserId: string;
  canManage: boolean;
  state: EmployeeFilterState;
}

function NewButton(): React.JSX.Element {
  return (
    <Button
      component={Link}
      to={AppRoutes.EmployeeNew}
      variant="contained"
      startIcon={<PersonAdd />}
    >
      {EmployeeMessages.newEmployee}
    </Button>
  );
}

function Heading({ canManage }: { canManage: boolean }): React.JSX.Element {
  return (
    <Stack
      direction="row"
      spacing={2}
      sx={{ alignItems: 'center', justifyContent: 'space-between' }}
    >
      <Typography variant="h4" component="h1">
        {EmployeeMessages.title}
      </Typography>
      {canManage && (
        <Stack direction="row" spacing={1}>
          <Button component={Link} to={AppRoutes.EmployeeImport} startIcon={<UploadFile />}>
            Import CSV
          </Button>
          <NewButton />
        </Stack>
      )}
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

function NoMatch({ onClear }: { onClear: () => void }): React.JSX.Element {
  return (
    <Alert severity="info" action={<Button onClick={onClear}>{ProfileMessages.clear}</Button>}>
      {ProfileMessages.noMatch}
    </Alert>
  );
}

function useDirectory({ filters, page }: EmployeeFilterState): UseQueryResult<EmployeePage> {
  return useQuery({
    queryKey: ['employees', page, filters],
    queryFn: () => listEmployees(page, { ...filters }),
    placeholderData: keepPreviousData,
  });
}

function Results({ currentUserId, canManage, state }: ResultsProps): React.JSX.Element {
  const { filters, page, goTo, clear } = state;
  const people = useDirectory(state);
  const [resetting, setResetting] = useState<EmployeeSummary | null>(null);
  if (people.isError) return <LoadFailed onRetry={() => void people.refetch()} />;
  if (people.data === undefined) return <FullPageSpinner />;
  if (people.data.items.length === 0) return <NoMatch onClear={clear} />;
  const sortBy = (sort: string): void => {
    state.change({ sort });
  };
  const close = (): void => {
    setResetting(null);
  };
  return (
    <>
      <EmployeesTable
        people={people.data.items}
        currentUserId={currentUserId}
        onReset={setResetting}
        canManage={canManage}
        sort={filters.sort}
        onSort={sortBy}
      />
      <Pages total={people.data.totalCount} page={page} onChange={goTo} />
      {resetting !== null && <ResetPasswordDialog person={resetting} onClose={close} />}
    </>
  );
}

export function EmployeesPage(props: {
  currentUserId: string;
  canManage: boolean;
}): React.JSX.Element {
  const state = useEmployeeFilters();
  return (
    <Stack spacing={3}>
      <Heading canManage={props.canManage} />
      <EmployeeFilters state={state} canManage={props.canManage} />
      <Results {...props} state={state} />
    </Stack>
  );
}
