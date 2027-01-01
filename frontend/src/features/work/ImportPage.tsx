import { Alert, Button, Paper, Stack, TextField } from '@mui/material';
import { useMutation } from '@tanstack/react-query';
import { useState } from 'react';
import { apiRequest } from '@/shared/api/apiClient';
import { errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor } from '@/shared/constants/messages';
import { formCard } from '@/shared/theme/theme';
import { DataTable, type Column } from './DataTable';
import { Page } from './kit';

interface ImportResult {
  line: number;
  email: string;
  created: boolean;
  temporaryPassword: string | null;
  problem: string | null;
}

/** The server sends an error code, or a sentence of its own. */
const problemText = (problem: string): string =>
  /^[A-Z_]+$/.test(problem) ? errorMessageFor(problem) : problem;

const columns: Column<ImportResult>[] = [
  ['Line', (row) => row.line],
  ['Email', (row) => row.email],
  ['Result', (row) => (row.created ? 'Created' : problemText(row.problem ?? ''))],
  ['Temporary password', (row) => row.temporaryPassword],
];

function Source(props: { text: string; onChange: (text: string) => void }): React.JSX.Element {
  const pick = (event: React.ChangeEvent<HTMLInputElement>): void => {
    void event.target.files?.[0]?.text().then(props.onChange);
  };
  return (
    <>
      <Button component="label" variant="outlined" sx={{ alignSelf: 'flex-start' }}>
        Choose CSV file
        <input hidden type="file" accept=".csv,text/csv" onChange={pick} />
      </Button>
      <TextField
        label="CSV: first name, last name, email, joining date (yyyy-MM-dd), role, office (optional)"
        multiline
        minRows={6}
        value={props.text}
        onChange={(event) => {
          props.onChange(event.target.value);
        }}
      />
    </>
  );
}

function Results({ rows }: { rows: ImportResult[] }): React.JSX.Element {
  return (
    <>
      <Alert severity="warning">
        Temporary passwords are shown only now. Copy them before leaving this page.
      </Alert>
      <DataTable label="Import results" rows={rows} columns={columns} />
    </>
  );
}

export function ImportPage(): React.JSX.Element {
  const [text, setText] = useState('firstName,lastName,email,joiningDate,role,office\n');
  const run = useMutation({
    meta: { silent: true },
    mutationFn: () =>
      apiRequest<ImportResult[]>('/employee-imports', { method: 'POST', body: { text } }),
  });
  return (
    <Page title="Import employees">
      <Paper variant="outlined" component={Stack} spacing={2} sx={formCard}>
        <Source text={text} onChange={setText} />
        <Button
          variant="contained"
          sx={{ alignSelf: 'flex-start' }}
          loading={run.isPending}
          onClick={() => {
            run.mutate();
          }}
        >
          Import
        </Button>
      </Paper>
      {run.error !== null && (
        <Alert severity="error">{errorMessageFor(errorCodeOf(run.error))}</Alert>
      )}
      {run.data !== undefined && <Results rows={run.data} />}
    </Page>
  );
}
