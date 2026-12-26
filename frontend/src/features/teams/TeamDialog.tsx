import {
  useMutation,
  useQuery,
  useQueryClient,
  type UseMutationResult,
} from '@tanstack/react-query';
import { useState } from 'react';
import { TeamFields } from '@/features/teams/TeamFields';
import { listCandidates, saveTeam, type Team, type TeamInput } from '@/features/teams/teamsApi';
import { FormDialog } from '@/shared/components/FormDialog';
import { TeamMessages } from '@/shared/constants/teamMessages';

const initialValues = (team: Team | null): TeamInput => ({
  name: team?.name ?? '',
  description: team?.description ?? null,
  leadId: team?.leadId ?? null,
  isActive: team?.isActive ?? true,
});

function useSaveTeam(
  team: Team | null,
  values: TeamInput,
  onSaved: () => void,
): UseMutationResult<void, Error, void> {
  const queries = useQueryClient();
  return useMutation({
    mutationFn: async () => {
      await saveTeam(team, values);
      await queries.invalidateQueries();
      onSaved();
    },
  });
}

export function TeamDialog(props: { team: Team | null; onClose: () => void }): React.JSX.Element {
  const { team, onClose } = props;
  const [values, setValues] = useState(() => initialValues(team));
  const candidates = useQuery({ queryKey: ['teamCandidates'], queryFn: listCandidates });
  const save = useSaveTeam(team, values, onClose);
  return (
    <FormDialog
      title={team === null ? TeamMessages.newTeam : TeamMessages.editTeam}
      saveLabel={TeamMessages.save}
      canSave={values.name.trim().length > 1}
      isSaving={save.isPending}
      error={save.error}
      onSave={save.mutate}
      onClose={onClose}
    >
      <TeamFields
        values={values}
        candidates={candidates.data ?? []}
        teamId={team?.id}
        onChange={setValues}
      />
    </FormDialog>
  );
}
