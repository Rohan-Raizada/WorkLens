import { Chip, Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { AccountStatusAction } from '@/features/employees/AccountStatusAction';
import { AssignmentSections } from '@/features/employees/AssignmentSections';
import { EmployeeEditForm } from '@/features/employees/EmployeeEditForm';
import { getEmployee, type EmployeeDetail } from '@/features/employees/employeesApi';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';

function Heading(props: { person: EmployeeDetail; isSelf: boolean }): React.JSX.Element {
  const { person } = props;
  return (
    <Stack direction="row" spacing={2} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
      <Typography variant="h4" component="h1">
        {person.displayName}
      </Typography>
      <Chip label={person.employeeCode} variant="outlined" />
      <Chip
        label={person.isActive ? EmployeeMessages.active : EmployeeMessages.inactive}
        color={person.isActive ? 'success' : 'default'}
      />
      <Stack direction="row" sx={{ ml: 'auto' }}>
        {!props.isSelf && <AccountStatusAction person={person} />}
      </Stack>
    </Stack>
  );
}

function Sections(props: {
  person: EmployeeDetail;
  isSelf: boolean;
  reloads: number;
  onReload: () => void;
}): React.JSX.Element {
  const { person, onReload } = props;
  const reloads = props.reloads.toString();
  return (
    <>
      <EmployeeEditForm
        key={`${person.id}-${reloads}-${String(person.isActive)}`}
        person={person}
        onReload={onReload}
      />
      <AssignmentSections
        key={`assignments-${reloads}`}
        person={person}
        isSelf={props.isSelf}
        onReload={onReload}
      />
    </>
  );
}

export function EmployeeDetailPage(props: {
  employeeId: string;
  currentUserId: string;
}): React.JSX.Element {
  const person = useQuery({
    queryKey: ['employee', props.employeeId],
    queryFn: () => getEmployee(props.employeeId),
    refetchOnWindowFocus: false,
  });
  // A reload starts the form again; a save by someone else must not wipe what was typed.
  const [reloads, setReloads] = useState(0);
  if (person.isError) return <LoadFailed onRetry={() => void person.refetch()} />;
  if (person.data === undefined) return <FullPageSpinner />;
  const reload = (): void => {
    void person.refetch().then(() => {
      setReloads((count) => count + 1);
    });
  };
  return (
    <Stack spacing={3}>
      <Heading person={person.data} isSelf={person.data.id === props.currentUserId} />
      <Sections
        person={person.data}
        isSelf={person.data.id === props.currentUserId}
        reloads={reloads}
        onReload={reload}
      />
    </Stack>
  );
}
