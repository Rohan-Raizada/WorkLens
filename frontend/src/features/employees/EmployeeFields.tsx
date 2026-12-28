import { BadgeOutlined, MailOutlined } from '@mui/icons-material';
import { Box, Radio, InputAdornment, TextField, Typography } from '@mui/material';
import { useEffect, useId, useRef } from 'react';
import type { RoleOption } from '@/features/employees/employeesApi';
import type { EmployeeFormState } from '@/features/employees/useEmployeeForm';
import { errorCodeOf } from '@/shared/api/ApiError';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';
import { ErrorCodes } from '@/shared/constants/errorCodes';
import { errorMessageFor } from '@/shared/constants/messages';
import { emailProblem, nameProblem } from '@/shared/validation';

export const fieldGrid = {
  display: 'grid',
  gap: 2,
  gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))',
  alignItems: 'start',
} as const;

const startIcon = (icon: React.ReactNode): { input: { startAdornment: React.ReactNode } } => ({
  input: { startAdornment: <InputAdornment position="start">{icon}</InputAdornment> },
});

interface FieldProps {
  form: EmployeeFormState;
  name: 'firstName' | 'lastName' | 'joiningDate';
  label: string;
  type?: string;
}

export function Field(props: FieldProps): React.JSX.Element {
  const { form, name, label, type = 'text' } = props;
  const problem = type === 'text' ? nameProblem(form.values[name]) : null;
  return (
    <TextField
      error={problem !== null}
      helperText={problem}
      label={label}
      type={type}
      required

      value={form.values[name]}
      {...(type === 'text' && { slotProps: startIcon(<BadgeOutlined fontSize="small" />) })}
      onChange={(event) => {
        form.change({ [name]: event.target.value });
      }}
    />
  );
}

/** A taken address is shown on this field, which also receives focus. */
function EmailField({ form }: { form: EmployeeFormState }): React.JSX.Element {
  const input = useRef<HTMLInputElement>(null);
  const { error } = form.creation;
  const code = error === null ? null : errorCodeOf(error);
  const isTaken = code === ErrorCodes.EmailDuplicate;
  useEffect(() => {
    if (isTaken) input.current?.focus();
  }, [isTaken]);
  const problem = isTaken ? errorMessageFor(code) : emailProblem(form.values.email);
  return (
    <TextField
      label={EmployeeMessages.email}
      type="email"
      required
      inputRef={input}
      value={form.values.email}
      error={problem !== null}
      helperText={problem ?? EmployeeMessages.emailHelp}
      slotProps={startIcon(<MailOutlined fontSize="small" />)}
      sx={{ gridColumn: '1 / -1' }}
      onChange={(event) => {
        form.change({ email: event.target.value });
      }}
    />
  );
}

export function PersonFields({ form }: { form: EmployeeFormState }): React.JSX.Element {
  return (
    <Box sx={fieldGrid}>
      <Field form={form} name="firstName" label={EmployeeMessages.firstName} />
      <Field form={form} name="lastName" label={EmployeeMessages.lastName} />
      <EmailField form={form} />
    </Box>
  );
}

const cardStyle = (isChecked: boolean, isTaken: boolean): object => ({
  display: 'flex',
  gap: 1,
  p: 1.5,
  border: 1,
  borderRadius: 2,
  cursor: isTaken ? 'default' : 'pointer',
  opacity: isTaken ? 0.6 : 1,
  borderColor: isChecked ? 'primary.main' : 'divider',
  bgcolor: isChecked ? 'action.selected' : 'transparent',
  transition: 'border-color 150ms, background-color 150ms',
  '&:hover': { borderColor: isTaken ? 'divider' : 'primary.main' },
});

const detailOf = (role: RoleOption, isTaken: boolean): string =>
  isTaken
    ? EmployeeMessages.roleTaken(role.holderName ?? '')
    : (EmployeeMessages.roleHelp[role.name] ?? EmployeeMessages.customRole);

/** The whole card picks the role; the role name stays the button's accessible name. */
function RoleCard(props: {
  role: RoleOption;
  isChecked: boolean;
  isTaken: boolean;
  onPick: (id: string) => void;
}): React.JSX.Element {
  const { role, isChecked, isTaken, onPick } = props;
  const detailId = useId();
  const detail = detailOf(role, isTaken);
  return (
    <Box component="label" sx={cardStyle(isChecked, isTaken)}>
      <Radio
        name="role"
        checked={isChecked}
        disabled={isTaken}
        sx={{ p: 0, alignSelf: 'flex-start' }}
        slotProps={{ input: { 'aria-label': role.name, 'aria-describedby': detailId } }}
        onChange={() => {
          onPick(role.id);
        }}
      />
      <Box>
        <Typography variant="subtitle2">{role.name}</Typography>
        <Typography id={detailId} variant="caption" color="text.secondary">
          {detail}
        </Typography>
      </Box>
    </Box>
  );
}

const fieldsetStyle = { border: 0, p: 0, m: 0, minWidth: 0, width: '100%' } as const;

export function RolePicker(props: {
  selected: string[];
  roles: RoleOption[];
  /** Roles the person already has, which are never shown as filled by someone else. */
  held?: string[];
  onChange: (roleIds: string[]) => void;
}): React.JSX.Element {
  // Someone given several roles earlier has none picked until one is chosen.
  const picked = props.selected.length === 1 ? props.selected[0] : undefined;
  return (
    <Box component="fieldset" sx={fieldsetStyle}>
      <Typography component="legend" variant="subtitle2" sx={{ mb: 1 }}>
        {EmployeeMessages.rolesRequired}
      </Typography>
      <Box sx={fieldGrid}>
        {props.roles.map((role) => (
          <RoleCard
            key={role.id}
            role={role}
            isChecked={picked === role.id}
            isTaken={Boolean(role.holderName) && !(props.held ?? []).includes(role.id)}
            onPick={(id) => {
              props.onChange([id]);
            }}
          />
        ))}
      </Box>
    </Box>
  );
}
