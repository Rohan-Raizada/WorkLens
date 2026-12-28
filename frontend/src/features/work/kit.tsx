import { Alert, Box, Button, Stack, Typography } from '@mui/material';
import { useState } from 'react';
import { errorCodeOf } from '@/shared/api/ApiError';
import { FormDialog } from '@/shared/components/FormDialog';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { errorMessageFor } from '@/shared/constants/messages';
import type { UseQueryResult } from '@tanstack/react-query';
import { useAct, type Call } from './data';
import { problemOf } from './fieldRules';
import { Input, type Field } from './Input';

export type Values = Record<string, string>;

/** Empty inputs are sent as null. */
export const toBody = (values: Values): Record<string, string | null> =>
  Object.fromEntries(
    Object.entries(values).map(([key, value]) => [key, value === '' ? null : value]),
  );

interface EntityDialogProps {
  title: string;
  fields: Field[];
  initial?: Values;
  call: (values: Values) => Call;
  onClose: () => void;
  onChange?: (values: Values) => void;
}

function DialogFields(props: {
  fields: Field[];
  values: Values;
  onChange: (values: Values) => void;
}): React.JSX.Element {
  return (
    <Box
      sx={{ display: 'grid', gap: 2, gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))' }}
    >
      {props.fields.map((field) => (
        <Input
          key={field.name}
          field={field}
          value={props.values[field.name] ?? ''}
          problem={problemOf(field, props.values)}
          onChange={(value) => {
            props.onChange({ ...props.values, [field.name]: value });
          }}
        />
      ))}
    </Box>
  );
}

export function EntityDialog(props: EntityDialogProps): React.JSX.Element {
  const [values, setValues] = useState<Values>(props.initial ?? {});
  const act = useAct();
  const isFilled = (field: Field): boolean =>
    field.required !== true || (values[field.name] ?? '') !== '';
  const save = (): void => {
    act.mutate(props.call(values), { onSuccess: props.onClose });
  };
  const change = (next: Values): void => {
    setValues(next);
    props.onChange?.(next);
  };
  return (
    <FormDialog
      title={props.title}
      saveLabel="Save"
      canSave={props.fields.every((field) => isFilled(field) && problemOf(field, values) === null)}
      isSaving={act.isPending}
      error={act.error}
      onClose={props.onClose}
      onSave={save}
    >
      <DialogFields fields={props.fields} values={values} onChange={change} />
    </FormDialog>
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
  const run = (): void => {
    act.mutate(props.call);
  };
  return (
    <>
      <Button size="small" loading={act.isPending} onClick={run}>
        {props.label}
      </Button>
      {act.error !== null && (
        <Alert severity="error">{errorMessageFor(errorCodeOf(act.error))}</Alert>
      )}
    </>
  );
}

interface AskProps {
  label: string;
  title?: string;
  fields: Field[];
  initial?: Values;
  call: (values: Values) => Call;
  variant?: 'contained' | 'text' | 'outlined';
}

/** A button that asks for details before making its call. */
export function AskButton(props: AskProps): React.JSX.Element {
  const [isOpen, setIsOpen] = useState(false);
  const close = (): void => {
    setIsOpen(false);
  };
  return (
    <>
      <Button
        size={props.variant === 'contained' ? 'medium' : 'small'}
        variant={props.variant ?? 'text'}
        onClick={() => {
          setIsOpen(true);
        }}
      >
        {props.label}
      </Button>
      {isOpen && <AskDialog {...props} onClose={close} />}
    </>
  );
}

function AskDialog(props: AskProps & { onClose: () => void }): React.JSX.Element {
  return (
    <EntityDialog
      title={props.title ?? props.label}
      fields={props.fields}
      call={props.call}
      {...(props.initial ? { initial: props.initial } : {})}
      onClose={props.onClose}
    />
  );
}
