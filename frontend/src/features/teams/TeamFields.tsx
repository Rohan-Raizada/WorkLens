import { MenuItem, Stack, TextField } from '@mui/material';
import type { TeamCandidate, TeamInput } from '@/features/teams/teamsApi';
import { TeamMessages } from '@/shared/constants/teamMessages';

interface FieldsProps {
  values: TeamInput;
  candidates: TeamCandidate[];
  onChange: (values: TeamInput) => void;
}

/** Leads and above can be chosen; whoever leads now stays in the list. */
function LeadField(props: FieldsProps): React.JSX.Element {
  const { values, candidates, onChange } = props;
  const leads = candidates.filter((person) => person.canLead || person.id === values.leadId);
  return (
    <TextField
      select
      label={TeamMessages.lead}
      value={values.leadId ?? ''}
      onChange={(event) => {
        onChange({ ...values, leadId: event.target.value || null });
      }}
    >
      <MenuItem value="">{TeamMessages.noLead}</MenuItem>
      {leads.map((person) => (
        <MenuItem key={person.id} value={person.id}>
          {person.displayName}
        </MenuItem>
      ))}
    </TextField>
  );
}

export function TeamFields(props: FieldsProps): React.JSX.Element {
  const { values, onChange } = props;
  return (
    <Stack spacing={2} sx={{ pt: 1 }}>
      <TextField
        label={TeamMessages.name}
        slotProps={{ htmlInput: { maxLength: 80 } }}
        required
        value={values.name}
        onChange={(event) => {
          onChange({ ...values, name: event.target.value });
        }}
      />
      <TextField
        label={TeamMessages.description}
        slotProps={{ htmlInput: { maxLength: 300 } }}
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
