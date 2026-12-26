import { Alert, Autocomplete, Stack, TextField } from '@mui/material';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { addMembers, listCandidates, type TeamCandidate } from '@/features/teams/teamsApi';
import { FormDialog } from '@/shared/components/FormDialog';
import { TeamMessages } from '@/shared/constants/teamMessages';

function Picker(props: {
  teamId: string;
  chosen: TeamCandidate[];
  onChange: (chosen: TeamCandidate[]) => void;
}): React.JSX.Element {
  const candidates = useQuery({ queryKey: ['teamCandidates'], queryFn: listCandidates });
  const outside = (candidates.data ?? []).filter((person) => person.teamId !== props.teamId);
  return (
    <Stack spacing={2} sx={{ pt: 1 }}>
      <Autocomplete
        multiple
        options={outside}
        value={props.chosen}
        getOptionLabel={(person) => person.displayName}
        getOptionKey={(person) => person.id}
        onChange={(_event, chosen) => {
          props.onChange(chosen);
        }}
        renderInput={(params) => <TextField {...params} label={TeamMessages.employees} />}
      />
      {props.chosen
        .filter((person) => person.teamName !== null)
        .map((person) => (
          <Alert key={person.id} severity="warning">
            {TeamMessages.willMove(person.displayName, person.teamName ?? '')}
          </Alert>
        ))}
    </Stack>
  );
}

export function AddMembersDialog(props: {
  teamId: string;
  onClose: () => void;
}): React.JSX.Element {
  const [chosen, setChosen] = useState<TeamCandidate[]>([]);
  const queries = useQueryClient();
  const add = useMutation({
    mutationFn: async () => {
      await addMembers(
        props.teamId,
        chosen.map((person) => person.id),
      );
      await queries.invalidateQueries();
      props.onClose();
    },
  });
  return (
    <FormDialog
      title={TeamMessages.addMembers}
      saveLabel={TeamMessages.add}
      canSave={chosen.length > 0}
      isSaving={add.isPending}
      error={add.error}
      onSave={add.mutate}
      onClose={props.onClose}
    >
      <Picker teamId={props.teamId} chosen={chosen} onChange={setChosen} />
    </FormDialog>
  );
}
