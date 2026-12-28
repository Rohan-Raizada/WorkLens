import { Alert, Button, Paper, Stack, TextField } from '@mui/material';
import { useMutation, useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { useState } from 'react';
import { saveProfile, type Profile } from '@/features/profile/profileApi';
import { errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor } from '@/shared/constants/messages';
import { ProfileMessages } from '@/shared/constants/profileMessages';
import { formCard } from '@/shared/theme/theme';
import { nameProblem, phoneProblem } from '@/shared/validation';

interface Values {
  preferredName: string;
  phone: string;
}

function useSaveProfile(profile: Profile, values: Values): UseMutationResult<void, Error, void> {
  const queries = useQueryClient();
  return useMutation({
    meta: { silent: true },
    mutationFn: async () => {
      await saveProfile(profile, values);
      await queries.invalidateQueries({ queryKey: ['profile'] });
    },
  });
}

function Fields(props: { values: Values; onChange: (values: Values) => void }): React.JSX.Element {
  const { values, onChange } = props;
  return (
    <>
      <TextField
        label={ProfileMessages.preferredName}
        error={nameProblem(values.preferredName) !== null}
        helperText={nameProblem(values.preferredName)}
        value={values.preferredName}
        onChange={(event) => {
          onChange({ ...values, preferredName: event.target.value });
        }}
      />
      <TextField
        label={ProfileMessages.phone}
        error={phoneProblem(values.phone) !== null}
        helperText={phoneProblem(values.phone) ?? ProfileMessages.phoneHelp}
        value={values.phone}
        onChange={(event) => {
          onChange({ ...values, phone: event.target.value });
        }}
      />
    </>
  );
}

export function ProfileForm({ profile }: { profile: Profile }): React.JSX.Element {
  const [values, setValues] = useState<Values>({
    preferredName: profile.preferredName ?? '',
    phone: profile.phone ?? '',
  });
  const save = useSaveProfile(profile, values);
  return (
    <Paper variant="outlined" component={Stack} spacing={2} sx={{ ...formCard, maxWidth: 480 }}>
      {save.isError && <Alert severity="error">{errorMessageFor(errorCodeOf(save.error))}</Alert>}
      {save.isSuccess && <Alert severity="success">{ProfileMessages.saved}</Alert>}
      <Fields values={values} onChange={setValues} />
      <Button
        variant="contained"
        sx={{ alignSelf: 'flex-start' }}
        loading={save.isPending}
        disabled={(nameProblem(values.preferredName) ?? phoneProblem(values.phone)) !== null}
        onClick={() => {
          save.mutate();
        }}
      >
        {ProfileMessages.save}
      </Button>
    </Paper>
  );
}
