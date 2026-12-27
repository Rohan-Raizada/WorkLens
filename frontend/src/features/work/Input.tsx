import { MenuItem, TextField } from '@mui/material';
import type { Option } from './data';

export interface Field {
  name: string;
  label: string;
  type?: 'password' | 'text' | 'number' | 'date' | 'datetime-local' | 'multiline' | 'select';
  options?: Option[];
  required?: boolean;
}

/** How each kind of field configures the text box. */
function kindOf(type: NonNullable<Field['type']>): object {
  if (type === 'select') return { select: true };
  if (type === 'multiline') return { multiline: true, minRows: 3 };
  const isDate = type === 'date' || type === 'datetime-local';
  return { type, slotProps: { inputLabel: isDate ? { shrink: true } : {} } };
}

export function Input(props: {
  field: Field;
  value: string;
  onChange: (value: string) => void;
}): React.JSX.Element {
  const { field } = props;
  const type = field.type ?? 'text';
  return (
    <TextField
      {...kindOf(type)}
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
