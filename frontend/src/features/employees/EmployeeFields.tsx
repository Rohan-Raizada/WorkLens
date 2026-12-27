import { BadgeOutlined, MailOutlined } from '@mui/icons-material';
import { Box, Checkbox, InputAdornment, TextField, Typography } from '@mui/material';
import { useEffect, useId, useRef } from 'react';
import type { RoleOption } from '@/features/employees/employeesApi';
import type { EmployeeFormState } from '@/features/employees/useEmployeeForm';
import { errorCodeOf } from '@/shared/api/ApiError';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';
import { ErrorCodes } from '@/shared/constants/errorCodes';
import { errorMessageFor } from '@/shared/constants/messages';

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
  return (
    <TextField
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
  return (
    <TextField
      label={EmployeeMessages.email}
      type="email"
      required
      inputRef={input}
      value={form.values.email}
      error={isTaken}
      helperText={isTaken ? errorMessageFor(code) : EmployeeMessages.emailHelp}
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

const cardStyle = (isChecked: boolean): object => ({
  display: 'flex',
  gap: 1,
  p: 1.5,
  border: 1,
  borderRadius: 2,
  cursor: 'pointer',
  borderColor: isChecked ? 'primary.main' : 'divider',
  bgcolor: isChecked ? 'action.selected' : 'transparent',
  transition: 'border-color 150ms, background-color 150ms',
  '&:hover': { borderColor: 'primary.main' },
});

/** The whole card ticks the box; the role name stays the box's accessible name. */
function RoleCard(props: {
  role: RoleOption;
  isChecked: boolean;
  onToggle: (id: string) => void;
}): React.JSX.Element {
  const { role, isChecked, onToggle } = props;
  const detailId = useId();
  const detail = EmployeeMessages.roleHelp[role.name] ?? EmployeeMessages.customRole;
  return (
    <Box component="label" sx={cardStyle(isChecked)}>
      <Checkbox
        checked={isChecked}
        sx={{ p: 0, alignSelf: 'flex-start' }}
        slotProps={{ input: { 'aria-label': role.name, 'aria-describedby': detailId } }}
        onChange={() => {
          onToggle(role.id);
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

const fieldsetStyle = { border: 0, p: 0, m: 0, minWidth: 0 } as const;

export function RolePicker(props: {
  selected: string[];
  roles: RoleOption[];
  onChange: (roleIds: string[]) => void;
}): React.JSX.Element {
  const { selected } = props;
  const toggle = (id: string): void => {
    const next = selected.includes(id) ? selected.filter((held) => held !== id) : [...selected, id];
    props.onChange(next);
  };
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
            isChecked={selected.includes(role.id)}
            onToggle={toggle}
          />
        ))}
      </Box>
    </Box>
  );
}
