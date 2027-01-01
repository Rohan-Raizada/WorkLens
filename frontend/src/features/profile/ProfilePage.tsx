import { Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { getProfile } from '@/features/profile/profileApi';
import { ProfileDetails } from '@/features/profile/ProfileDetails';
import { ProfileForm } from '@/features/profile/ProfileForm';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { ProfileMessages } from '@/shared/constants/profileMessages';

export function ProfilePage(): React.JSX.Element {
  const profile = useQuery({ queryKey: ['profile'], queryFn: getProfile });
  if (profile.isError) return <LoadFailed onRetry={() => void profile.refetch()} />;
  if (profile.data === undefined) return <FullPageSpinner />;
  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        {`${ProfileMessages.title}: ${profile.data.displayName}`}
      </Typography>
      <ProfileForm profile={profile.data} />
      <ProfileDetails profile={profile.data} />
    </Stack>
  );
}
