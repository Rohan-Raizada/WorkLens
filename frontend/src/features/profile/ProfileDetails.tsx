import { Paper, Stack, Typography } from '@mui/material';
import type { Profile } from '@/features/profile/profileApi';
import { ProfileMessages } from '@/shared/constants/profileMessages';

const rowsOf = (profile: Profile): [string, string | null][] => [
  [ProfileMessages.code, profile.employeeCode],
  [ProfileMessages.email, profile.email],
  [ProfileMessages.team, profile.teamName],
  [ProfileMessages.manager, profile.managerName],
  [ProfileMessages.office, profile.officeName],
  [ProfileMessages.roles, profile.roles.join(', ')],
  [ProfileMessages.joined, profile.joiningDate],
];

/** What HR manages, shown as text. */
export function ProfileDetails({ profile }: { profile: Profile }): React.JSX.Element {
  return (
    <Paper variant="outlined" sx={{ p: 3 }}>
      <Stack spacing={1}>
        <Typography variant="body2" color="text.secondary">
          {ProfileMessages.askHr}
        </Typography>
        {rowsOf(profile).map(([label, value]) => (
          <Stack key={label} direction="row" spacing={2}>
            <Typography variant="subtitle2" sx={{ width: 140 }}>
              {label}
            </Typography>
            <Typography>{value ?? ProfileMessages.none}</Typography>
          </Stack>
        ))}
      </Stack>
    </Paper>
  );
}
