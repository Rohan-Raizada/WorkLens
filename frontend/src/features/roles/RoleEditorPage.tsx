import { Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { useParams, useSearchParams } from 'react-router';
import { RoleForm, type RoleFormProps } from '@/features/roles/RoleForm';
import {
  getRole,
  listPermissions,
  type PermissionGroup,
  type RoleDetail,
} from '@/features/roles/rolesApi';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { RoleMessages } from '@/shared/constants/roleMessages';

type FormSource = Pick<RoleFormProps, 'initial' | 'target' | 'holders' | 'readOnly'>;

/** A blank form, a copy of another role, or the role being edited. */
function formSource(role: RoleDetail | undefined, isCopy: boolean): FormSource {
  if (role === undefined) {
    const initial = { name: '', description: '', permissionCodes: [] };
    return { initial, target: null, holders: 0, readOnly: false };
  }
  const { name, description, permissionCodes, isSingleHolder = false } = role;
  if (isCopy) {
    const initial = { name: RoleMessages.copyOf(name), description, permissionCodes };
    return { initial, target: null, holders: 0, readOnly: false };
  }
  return {
    initial: { name, description, permissionCodes, isSingleHolder },
    target: { id: role.id, version: role.version },
    holders: role.employeeCount,
    readOnly: role.isSystem,
  };
}

const headingFor = (source: FormSource): string => {
  if (source.target === null) return RoleMessages.newRole;
  return source.readOnly ? RoleMessages.viewRole : RoleMessages.editRole;
};

interface EditorData {
  sourceId: string | null;
  groups: PermissionGroup[] | undefined;
  existing: RoleDetail | undefined;
  isError: boolean;
  revision: number;
  reload: () => void;
}

/** Loads the permission catalog and, when editing or copying, the role. */
function useEditorData(sourceId: string | null): EditorData {
  const [revision, setRevision] = useState(0);
  const groups = useQuery({ queryKey: ['permissions'], queryFn: listPermissions });
  const role = useQuery({
    queryKey: ['roles', sourceId],
    queryFn: () => getRole(sourceId ?? ''),
    enabled: sourceId !== null,
  });
  const reload = (): void => {
    void Promise.all([groups.refetch(), sourceId === null ? null : role.refetch()]).then(() => {
      setRevision((current) => current + 1);
    });
  };
  const isError = groups.isError || role.isError;
  return { sourceId, groups: groups.data, existing: role.data, isError, revision, reload };
}

export function RoleEditorPage({ held }: { held: readonly string[] }): React.JSX.Element {
  const { roleId } = useParams();
  const [search] = useSearchParams();
  const data = useEditorData(roleId ?? search.get('from'));

  if (data.isError) return <LoadFailed onRetry={data.reload} />;
  if (data.groups === undefined || (data.sourceId !== null && data.existing === undefined)) {
    return <FullPageSpinner />;
  }
  const source = formSource(data.existing, roleId === undefined);
  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        {headingFor(source)}
      </Typography>
      <RoleForm
        key={`${data.sourceId ?? 'new'}-${data.revision.toString()}`}
        {...source}
        groups={data.groups}
        held={held}
        onReload={data.reload}
      />
    </Stack>
  );
}
