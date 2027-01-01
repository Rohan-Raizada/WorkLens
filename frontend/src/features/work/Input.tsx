import { MenuItem, TextField } from '@mui/material';
import type { Option } from './data';

export interface Field {
  name: string;
  label: string;
  type?: 'password' | 'text' | 'number' | 'date' | 'datetime-local' | 'multiline' | 'select';
  options?: Option[];
  required?: boolean;
  minLength?: number;
  maxLength?: number;
  min?: number;
  max?: number;
  whole?: boolean;
  /** The field whose date this one must not precede. */
  notBefore?: string;
}

/** How each kind of field configures the text box. */
function kindOf({ type = 'text', maxLength }: Field): object {
  if (type === 'select') return { select: true };
  const limit = maxLength === undefined ? {} : { htmlInput: { maxLength } };
  if (type === 'multiline') return { multiline: true, minRows: 3, slotProps: limit };
  const isDate = type === 'date' || type === 'datetime-local';
  return { type, slotProps: { ...limit, inputLabel: isDate ? { shrink: true } : {} } };
}

export function Input(props: {
  field: Field;
  value: string;
  problem?: string | null;
  onChange: (value: string) => void;
}): React.JSX.Element {
  const { field } = props;
  const type = field.type ?? 'text';
  return (
    <TextField
      {...kindOf(field)}
      error={Boolean(props.problem)}
      helperText={props.problem}
      label={field.label}
      required={field.required ?? false}
      value={props.value}
      onChange={(event) => {
        props.onChange(event.target.value);
      }}
      sx={{ minWidth: 180, ...(type === 'multiline' && { gridColumn: '1 / -1' }) }}
    >
      {type === 'select' && <MenuItem value="">—</MenuItem>}
      {field.options?.map((option) => (
        <MenuItem key={option.value} value={option.value}>
          {option.label}
        </MenuItem>
      ))}
    </TextField>
  );
}
