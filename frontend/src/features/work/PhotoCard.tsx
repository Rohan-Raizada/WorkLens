import { Alert, Avatar, Button, Stack, Typography } from '@mui/material';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { apiBlob, apiRequest } from '@/shared/api/apiClient';
import { errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor } from '@/shared/constants/messages';

/** The picture as a data address, so there is nothing to release afterwards. */
async function loadPhoto(employeeId: string): Promise<string> {
  const blob = await apiBlob(`/photos/${employeeId}`);
  if (blob.size === 0) return '';
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => {
      resolve(typeof reader.result === 'string' ? reader.result : '');
    };
    reader.onerror = () => {
      reject(new Error('The photo could not be read.'));
    };
    reader.readAsDataURL(blob);
  });
}

function send(file: File | null): Promise<unknown> {
  if (file === null) return apiRequest('/photos/me', { method: 'DELETE' });
  const form = new FormData();
  form.append('file', file);
  return apiRequest('/photos/me', { method: 'PUT', body: form });
}

function Controls(props: {
  url: string;
  onChange: (file: File | null) => void;
}): React.JSX.Element {
  const pick = (event: React.ChangeEvent<HTMLInputElement>): void => {
    const file = event.target.files?.[0];
    if (file) props.onChange(file);
  };
  return (
    <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
      <Avatar {...(props.url ? { src: props.url } : {})} sx={{ width: 96, height: 96 }} />
      <Button component="label" variant="outlined">
        Upload photo
        <input hidden type="file" accept="image/png,image/jpeg,image/webp" onChange={pick} />
      </Button>
      {props.url !== '' && (
        <Button
          onClick={() => {
            props.onChange(null);
          }}
        >
          Remove
        </Button>
      )}
    </Stack>
  );
}

export function PhotoCard({ employeeId }: { employeeId: string }): React.JSX.Element {
  const queries = useQueryClient();
  const key = ['photo', employeeId];
  const photo = useQuery({ queryKey: key, queryFn: () => loadPhoto(employeeId) });
  const change = useMutation({
    mutationFn: send,
    onSuccess: () => queries.invalidateQueries({ queryKey: key }),
  });
  return (
    <Stack spacing={1} sx={{ mt: 3 }}>
      <Typography variant="h6">Photo</Typography>
      <Controls url={photo.data ?? ''} onChange={change.mutate} />
      <Typography variant="caption">
        PNG, JPEG or WebP, up to 2 MB, at least 128 pixels wide and tall.
      </Typography>
      {change.error !== null && (
        <Alert severity="error">{errorMessageFor(errorCodeOf(change.error))}</Alert>
      )}
    </Stack>
  );
}
