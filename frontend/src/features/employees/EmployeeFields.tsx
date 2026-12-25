import { Box, Checkbox, FormControlLabel, FormGroup, TextField, Typography } from '@mui/material';
import { useEffect, useRef } from 'react';
import type { RoleOption } from '@/features/employees/employeesApi';
import type { EmployeeFormState } from '@/features/employees/useEmployeeForm';
import { errorCodeOf } from '@/shared/api/ApiError';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';
import { ErrorCodes } from '@/shared/constants/errorCodes';
import { errorMessageFor } from '@/shared/constants/messages';

interface FieldProps {
  form: EmployeeFormState;
  name: 'firstName' | 'lastName' | 'joiningDate';
  label: string;
  type?: string;
}

function Field({ form, name, label, type = 'text' }: FieldProps): React.JSX.Element {
  return (
    <TextField
      label={label}
      type={type}
      required
      value={form.values[name]}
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
      onChange={(event) => {
        form.change({ email: event.target.value });
      }}
    />
  );
}

export function PersonFields({ form }: { form: EmployeeFormState }): React.JSX.Element {
  return (
    <Box
      sx={{ display: 'grid', gap: 2, gridTemplateColumns: 'repeat(auto-fit, minmax(240px, 1fr))' }}
    >
      <Field form={form} name="firstName" label={EmployeeMessages.firstName} />
      <Field form={form} name="lastName" label={EmployeeMessages.lastName} />
      <EmailField form={form} />
      <Field form={form} name="joiningDate" label={EmployeeMessages.joiningDate} type="date" />
    </Box>
  );
}

function RoleBox(props: {
  role: RoleOption;
  isChecked: boolean;
  onToggle: (id: string) => void;
}): React.JSX.Element {
  const { role, isChecked, onToggle } = props;
  const toggle = (): void => {
    onToggle(role.id);
  };
  const box = <Checkbox checked={isChecked} onChange={toggle} />;
  return <FormControlLabel control={box} label={role.name} />;
}

const fieldsetStyle = { border: 1, borderColor: 'divider', borderRadius: 2, p: 2, m: 0 } as const;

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
      <Typography component="legend" variant="subtitle2" sx={{ px: 1 }}>
        {EmployeeMessages.rolesRequired}
      </Typography>
      <FormGroup row>
        {props.roles.map((role) => (
          <RoleBox
            key={role.id}
            role={role}
            isChecked={selected.includes(role.id)}
            onToggle={toggle}
          />
        ))}
      </FormGroup>
    </Box>
  );
}
