import {
  Alert,
  Button,
  MenuItem,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
  Typography,
} from '@mui/material';
import { useMutation, useQuery, useQueryClient, type UseQueryResult } from '@tanstack/react-query';
import { useState } from 'react';
import { apiRequest, type RequestOptions } from '@/shared/api/apiClient';
import { errorCodeOf } from '@/shared/api/ApiError';
import { FormDialog } from '@/shared/components/FormDialog';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { errorMessageFor } from '@/shared/constants/messages';

export interface Option {
  value: string;
  label: string;
}

export interface Field {
  name: string;
  label: string;
  type?: 'text' | 'number' | 'date' | 'datetime-local' | 'multiline' | 'select';
  options?: Option[];
  required?: boolean;
}

export type Values = Record<string, string>;

export interface Call extends RequestOptions {
  path: string;
}

export const useApi = <T,>(path: string, enabled = true): UseQueryResult<T> =>
  useQuery({ queryKey: ['work', path], queryFn: () => apiRequest<T>(path), enabled });

export const useLookup = (kind: string, projectId?: string, enabled = true): Option[] => {
  const query = projectId ? `?projectId=${projectId}` : '';
  const items = useApi<{ id: string; name: string }[]>(`/lookups/${kind}${query}`, enabled);
  return (items.data ?? []).map((item) => ({ value: item.id, label: item.name }));
};

export function useAct() {
  const queries = useQueryClient();
  return useMutation({
    mutationFn: ({ path, ...options }: Call) => apiRequest<unknown>(path, options),
    onSuccess: () => queries.invalidateQueries(),
  });
}

/** Empty inputs are sent as null. */
export const toBody = (values: Values): Record<string, string | null> =>
  Object.fromEntries(
    Object.entries(values).map(([key, value]) => [key, value === '' ? null : value]),
  );

export function Input(props: {
  field: Field;
  value: string;
  onChange: (value: string) => void;
}): React.JSX.Element {
  const { field, value } = props;
  const type = field.type ?? 'text';
  return (
    <TextField
      label={field.label}
      required={field.required ?? false}
      select={type === 'select'}
      multiline={type === 'multiline'}
      minRows={type === 'multiline' ? 3 : undefined}
      type={type === 'select' || type === 'multiline' ? undefined : type}
      value={value}
      slotProps={{
        inputLabel: type === 'date' || type === 'datetime-local' ? { shrink: true } : {},
      }}
      onChange={(event) => {
        props.onChange(event.target.value);
      }}
      sx={{ minWidth: 180 }}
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

export function EntityDialog(props: {
  title: string;
  fields: Field[];
  initial?: Values;
  call: (values: Values) => Call;
  onClose: () => void;
  onChange?: (values: Values) => void;
}): React.JSX.Element {
  const [values, setValues] = useState<Values>(props.initial ?? {});
  const act = useAct();
  const canSave = props.fields.every(
    (field) => field.required !== true || (values[field.name] ?? '') !== '',
  );
  return (
    <FormDialog
      title={props.title}
      saveLabel="Save"
      canSave={canSave}
      isSaving={act.isPending}
      error={act.error}
      onClose={props.onClose}
      onSave={() => {
        act.mutate(props.call(values), { onSuccess: props.onClose });
      }}
    >
      <Stack spacing={2} sx={{ pt: 1 }}>
        {props.fields.map((field) => (
          <Input
            key={field.name}
            field={field}
            value={values[field.name] ?? ''}
            onChange={(value) => {
              const next = { ...values, [field.name]: value };
              setValues(next);
              props.onChange?.(next);
            }}
          />
        ))}
      </Stack>
    </FormDialog>
  );
}

export function DataTable<T>(props: {
  label: string;
  columns: [string, (row: T) => React.ReactNode][];
  rows: T[];
  actions?: (row: T) => React.ReactNode;
}): React.JSX.Element {
  if (props.rows.length === 0)
    return <Typography color="text.secondary">Nothing here yet.</Typography>;
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table size="small" aria-label={props.label}>
        <TableHead>
          <TableRow>
            {props.columns.map(([title]) => (
              <TableCell key={title}>{title}</TableCell>
            ))}
            {props.actions && <TableCell align="right">Actions</TableCell>}
          </TableRow>
        </TableHead>
        <TableBody>
          {props.rows.map((row, index) => (
            <TableRow key={index} hover>
              {props.columns.map(([title, cell]) => (
                <TableCell key={title}>{cell(row)}</TableCell>
              ))}
              {props.actions && <TableCell align="right">{props.actions(row)}</TableCell>}
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}

export function Loaded<T>(props: {
  query: UseQueryResult<T>;
  children: (data: T) => React.ReactNode;
}): React.JSX.Element {
  const { query } = props;
  if (query.isError) return <LoadFailed onRetry={() => void query.refetch()} />;
  if (query.data === undefined) return <FullPageSpinner />;
  return <>{props.children(query.data)}</>;
}

export function Page(props: {
  title: string;
  actions?: React.ReactNode;
  children: React.ReactNode;
}): React.JSX.Element {
  return (
    <Stack spacing={3}>
      <Stack direction="row" spacing={2} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
        <Typography variant="h4" component="h1" sx={{ flexGrow: 1 }}>
          {props.title}
        </Typography>
        {props.actions}
      </Stack>
      {props.children}
    </Stack>
  );
}

export function ActButton(props: { label: string; call: Call }): React.JSX.Element {
  const act = useAct();
  return (
    <>
      <Button size="small" loading={act.isPending} onClick={() => act.mutate(props.call)}>
        {props.label}
      </Button>
      {act.error !== null && (
        <Alert severity="error">{errorMessageFor(errorCodeOf(act.error))}</Alert>
      )}
    </>
  );
}

/** A button that asks for details before making its call. */
export function AskButton(props: {
  label: string;
  title?: string;
  fields: Field[];
  initial?: Values;
  call: (values: Values) => Call;
  variant?: 'contained' | 'text' | 'outlined';
}): React.JSX.Element {
  const [isOpen, setIsOpen] = useState(false);
  return (
    <>
      <Button
        size={props.variant === 'contained' ? 'medium' : 'small'}
        variant={props.variant ?? 'text'}
        onClick={() => setIsOpen(true)}
      >
        {props.label}
      </Button>
      {isOpen && (
        <EntityDialog
          title={props.title ?? props.label}
          fields={props.fields}
          call={props.call}
          {...(props.initial ? { initial: props.initial } : {})}
          onClose={() => setIsOpen(false)}
        />
      )}
    </>
  );
}

export const today = (): string => new Date().toLocaleDateString('en-CA');

export const hours = (minutes: number): string => `${Number((minutes / 60).toFixed(2))} h`;
