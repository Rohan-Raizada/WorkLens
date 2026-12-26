import { Alert, Avatar, Button, Stack, TextField, Typography } from '@mui/material';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { apiBlob, apiRequest } from '@/shared/api/apiClient';
import { errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor } from '@/shared/constants/messages';
import { DataTable, Page } from './kit';

function useObjectUrl(blob: Blob | undefined): string | undefined {
  const [url, setUrl] = useState<string>();
  useEffect(() => {
    if (!blob || blob.size === 0) {
      setUrl(undefined);
      return undefined;
    }
    const next = URL.createObjectURL(blob);
    setUrl(next);
    return () => URL.revokeObjectURL(next);
  }, [blob]);
  return url;
}

export function PhotoCard({ employeeId }: { employeeId: string }): React.JSX.Element {
  const queries = useQueryClient();
  const photo = useQuery({
    queryKey: ['photo', employeeId],
    queryFn: () => apiBlob(`/photos/${employeeId}`),
  });
  const url = useObjectUrl(photo.data);
  const change = useMutation({
    mutationFn: (file: File | null) => {
      if (file === null) return apiRequest('/photos/me', { method: 'DELETE' });
      const form = new FormData();
      form.append('file', file);
      return apiRequest('/photos/me', { method: 'PUT', body: form });
    },
    onSuccess: () => queries.invalidateQueries({ queryKey: ['photo', employeeId] }),
  });
  return (
    <Stack spacing={1} sx={{ mt: 3 }}>
      <Typography variant="h6">Photo</Typography>
      <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
        <Avatar {...(url ? { src: url } : {})} sx={{ width: 96, height: 96 }} alt="Profile photo" />
        <Button component="label" variant="outlined">
          Upload photo
          <input
            hidden
            type="file"
            accept="image/png,image/jpeg,image/webp"
            onChange={(event) => {
              const file = event.target.files?.[0];
              if (file) change.mutate(file);
            }}
          />
        </Button>
        {url && <Button onClick={() => change.mutate(null)}>Remove</Button>}
      </Stack>
      <Typography variant="caption">
        PNG, JPEG or WebP, up to 2 MB, at least 128 pixels wide and tall.
      </Typography>
      {change.error !== null && (
        <Alert severity="error">{errorMessageFor(errorCodeOf(change.error))}</Alert>
      )}
    </Stack>
  );
}

interface ImportResult {
  line: number;
  email: string;
  created: boolean;
  temporaryPassword: string | null;
  problem: string | null;
}

export function ImportPage(): React.JSX.Element {
  const [text, setText] = useState('firstName,lastName,email,joiningDate,role\n');
  const run = useMutation({
    mutationFn: () =>
      apiRequest<ImportResult[]>('/employee-imports', { method: 'POST', body: { text } }),
  });
  return (
    <Page title="Import employees">
      <Button component="label" variant="outlined" sx={{ alignSelf: 'flex-start' }}>
        Choose CSV file
        <input
          hidden
          type="file"
          accept=".csv,text/csv"
          onChange={(event) => void event.target.files?.[0]?.text().then(setText)}
        />
      </Button>
      <TextField
        label="CSV: first name, last name, email, joining date (yyyy-MM-dd), role"
        multiline
        minRows={6}
        value={text}
        onChange={(event) => setText(event.target.value)}
      />
      <Button
        variant="contained"
        sx={{ alignSelf: 'flex-start' }}
        loading={run.isPending}
        onClick={() => run.mutate()}
      >
        Import
      </Button>
      {run.error !== null && (
        <Alert severity="error">{errorMessageFor(errorCodeOf(run.error))}</Alert>
      )}
      {run.data !== undefined && (
        <>
          <Alert severity="warning">
            Temporary passwords are shown only now. Copy them before leaving this page.
          </Alert>
          <DataTable
            label="Import results"
            rows={run.data}
            columns={[
              ['Line', (row) => row.line],
              ['Email', (row) => row.email],
              ['Result', (row) => (row.created ? 'Created' : row.problem)],
              ['Temporary password', (row) => row.temporaryPassword],
            ]}
          />
        </>
      )}
    </Page>
  );
}
