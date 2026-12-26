import { MenuItem, Stack, TextField } from '@mui/material';
import type { TeamCandidate, TeamInput } from '@/features/teams/teamsApi';
import { TeamMessages } from '@/shared/constants/teamMessages';

interface FieldsProps {
  values: TeamInput;
  candidates: TeamCandidate[];
  onChange: (values: TeamInput) => void;
}

/** The lead choice, saying so when choosing somebody would move them. */
function LeadField(props: FieldsProps & { teamId: string | undefined }): React.JSX.Element {
  const { values, candidates, onChange, teamId } = props;
  const chosen = candidates.find((person) => person.id === values.leadId);
  const team = chosen?.teamId === teamId ? null : (chosen?.teamName ?? null);
  return (
    <TextField
      select
      label={TeamMessages.lead}
      value={values.leadId ?? ''}
      helperText={team === null ? '' : TeamMessages.willMove(chosen?.displayName ?? '', team)}
      onChange={(event) => {
        onChange({ ...values, leadId: event.target.value || null });
      }}
    >
      <MenuItem value="">{TeamMessages.noLead}</MenuItem>
      {candidates.map((person) => (
        <MenuItem key={person.id} value={person.id}>
          {person.displayName}
        </MenuItem>
      ))}
    </TextField>
  );
}

export function TeamFields(props: FieldsProps & { teamId: string | undefined }): React.JSX.Element {
  const { values, onChange } = props;
  return (
    <Stack spacing={2} sx={{ pt: 1 }}>
      <TextField
        label={TeamMessages.name}
        required
        value={values.name}
        onChange={(event) => {
          onChange({ ...values, name: event.target.value });
        }}
      />
      <TextField
        label={TeamMessages.description}
        multiline
        value={values.description ?? ''}
        onChange={(event) => {
          onChange({ ...values, description: event.target.value });
        }}
      />
      <LeadField {...props} />
    </Stack>
  );
}
