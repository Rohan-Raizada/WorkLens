import { Add } from '@mui/icons-material';
import { Button, Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { Link } from 'react-router';
import { DeleteRoleDialog } from '@/features/roles/DeleteRoleDialog';
import { listRoles, type RoleSummary } from '@/features/roles/rolesApi';
import { RolesTable } from '@/features/roles/RolesTable';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { RoleMessages } from '@/shared/constants/roleMessages';

function Heading(): React.JSX.Element {
  return (
    <Stack
      direction="row"
      spacing={2}
      sx={{ alignItems: 'center', justifyContent: 'space-between' }}
    >
      <Typography variant="h4" component="h1">
        {RoleMessages.title}
      </Typography>
      <Button component={Link} to={AppRoutes.RoleNew} variant="contained" startIcon={<Add />}>
        {RoleMessages.newRole}
      </Button>
    </Stack>
  );
}

export function RolesPage(): React.JSX.Element {
  const roles = useQuery({ queryKey: ['roles'], queryFn: listRoles });
  const [doomed, setDoomed] = useState<RoleSummary | null>(null);
  if (roles.isError) return <LoadFailed onRetry={() => void roles.refetch()} />;
  if (roles.data === undefined) return <FullPageSpinner />;

  return (
    <Stack spacing={3}>
      <Heading />
      <RolesTable roles={roles.data} onDelete={setDoomed} />
      {doomed !== null && (
        <DeleteRoleDialog
          role={doomed}
          onClose={() => {
            setDoomed(null);
          }}
        />
      )}
    </Stack>
  );
}
