import { Alert, Button, Checkbox, FormControlLabel, Paper, Stack, TextField } from '@mui/material';
import { Link } from 'react-router';
import { PermissionMatrix } from '@/features/roles/PermissionMatrix';
import type { PermissionGroup, RoleInput, RoleTarget } from '@/features/roles/rolesApi';
import {
  DESCRIPTION_MAX,
  NAME_MAX,
  useRoleForm,
  type RoleFormState,
} from '@/features/roles/useRoleForm';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { ErrorCodes } from '@/shared/constants/errorCodes';
import { errorMessageFor, Messages } from '@/shared/constants/messages';
import { RoleMessages } from '@/shared/constants/roleMessages';
import { formCard } from '@/shared/theme/theme';

export interface RoleFormProps {
  initial: RoleInput;
  target: RoleTarget;
  holders: number;
  readOnly: boolean;
  groups: PermissionGroup[];
  held: readonly string[];
  onReload: () => void;
}

function SaveFailure({
  code,
  onReload,
}: {
  code: string;
  onReload: () => void;
}): React.JSX.Element {
  const reload = <Button onClick={onReload}>{RoleMessages.reload}</Button>;
  const isConflict = code === ErrorCodes.ConcurrencyConflict;
  return (
    <Alert severity="error" action={isConflict ? reload : undefined}>
      {errorMessageFor(code)}
    </Alert>
  );
}

interface FieldProps {
  form: RoleFormState;
  readOnly: boolean;
}

function DescriptionField({ form, readOnly }: FieldProps): React.JSX.Element {
  return (
    <TextField
      label={RoleMessages.description}
      value={form.values.description}
      disabled={readOnly}
      slotProps={{ htmlInput: { maxLength: DESCRIPTION_MAX } }}
      onChange={(event) => {
        form.change({ description: event.target.value });
      }}
    />
  );
}

function SingleHolderField({ form }: FieldProps): React.JSX.Element {
  return (
    <FormControlLabel
      label={RoleMessages.singleHolder}
      control={
        <Checkbox
          checked={form.values.isSingleHolder === true}
          onChange={(event) => {
            form.change({ isSingleHolder: event.target.checked });
          }}
        />
      }
    />
  );
}

function TextFields({
  form,
  readOnly,
}: {
  form: RoleFormState;
  readOnly: boolean;
}): React.JSX.Element {
  return (
    <>
      <TextField
        label={RoleMessages.name}
        required
        value={form.values.name}
        disabled={readOnly}
        helperText={RoleMessages.nameHelp}
        slotProps={{ htmlInput: { maxLength: NAME_MAX } }}
        onChange={(event) => {
          form.change({ name: event.target.value });
        }}
      />
      <DescriptionField form={form} readOnly={readOnly} />
      {!readOnly && <SingleHolderField form={form} readOnly={readOnly} />}
    </>
  );
}

function Actions({
  form,
  readOnly,
}: {
  form: RoleFormState;
  readOnly: boolean;
}): React.JSX.Element {
  return (
    <Stack direction="row" spacing={1} sx={{ justifyContent: 'flex-end' }}>
      <Button component={Link} to={AppRoutes.Roles}>
        {readOnly ? RoleMessages.back : Messages.cancel}
      </Button>
      {!readOnly && (
        <Button type="submit" variant="contained" disabled={!form.canSave} loading={form.isSaving}>
          {RoleMessages.save}
        </Button>
      )}
    </Stack>
  );
}

const layout = { ...formCard, display: 'grid', gap: 2 } as const;

export function RoleForm(props: RoleFormProps): React.JSX.Element {
  const form = useRoleForm(props.initial, props.target, props.held);
  const submit = (event: React.SyntheticEvent): void => {
    event.preventDefault();
    form.submit();
  };
  return (
    <Paper variant="outlined" component="form" noValidate onSubmit={submit} sx={layout}>
      {props.readOnly && <Alert severity="info">{RoleMessages.systemReadOnly}</Alert>}
      {!props.readOnly && props.holders > 0 && (
        <Alert severity="info">{RoleMessages.affects(props.holders)}</Alert>
      )}
      {form.errorCode !== null && <SaveFailure code={form.errorCode} onReload={props.onReload} />}
      <TextFields form={form} readOnly={props.readOnly} />
      <PermissionMatrix
        groups={props.groups}
        selected={form.values.permissionCodes}
        held={props.held}
        readOnly={props.readOnly}
        onChange={(permissionCodes) => {
          form.change({ permissionCodes });
        }}
      />
      <Actions form={form} readOnly={props.readOnly} />
    </Paper>
  );
}
