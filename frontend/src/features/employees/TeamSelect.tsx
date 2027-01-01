import { TextField } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { listTeamOptions } from '@/features/employees/employeesApi';
import { ProfileMessages } from '@/shared/constants/profileMessages';

/** Shown once a team exists. */
export function TeamSelect(props: {
  value: string;
  onChange: (teamId: string) => void;
}): React.JSX.Element | null {
  const teams = useQuery({ queryKey: ['teamOptions'], queryFn: listTeamOptions });
  if ((teams.data ?? []).length === 0) return null;
  return (
    <TextField
      select
      label={ProfileMessages.team}
      value={props.value}
      slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
      onChange={(event) => {
        props.onChange(event.target.value);
      }}
    >
      <option value="">{ProfileMessages.noTeam}</option>
      {teams.data?.map((team) => (
        <option key={team.id} value={team.id}>
          {team.name}
        </option>
      ))}
    </TextField>
  );
}
