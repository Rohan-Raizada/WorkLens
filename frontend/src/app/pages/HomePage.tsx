import { Box, Stack, Typography } from '@mui/material';
import { visibleItems } from '@/app/navigation.config';
import { greetingFor } from '@/app/pages/greeting';
import { useAuth } from '@/features/auth/AuthContext';
import { DashboardCards } from '@/features/work/DashboardCards';
import { DashboardDetails } from '@/features/work/DashboardDetails';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { Messages } from '@/shared/constants/messages';
import { brandGradient } from '@/shared/theme/theme';

const longDate = new Intl.DateTimeFormat(undefined, {
  weekday: 'long',
  day: 'numeric',
  month: 'long',
});

function Hero({ name }: { name: string }): React.JSX.Element {
  const now = new Date();
  return (
    <Box
      sx={{
        p: { xs: 3, md: 5 },
        borderRadius: 4,
        color: 'common.white',
        background: brandGradient,
      }}
    >
      <Typography variant="overline">{longDate.format(now)}</Typography>
      <Typography variant="h4" component="h1">
        {`${greetingFor(now)}, ${name}`}
      </Typography>
    </Box>
  );
}

export function HomePage(): React.JSX.Element | null {
  const { state } = useAuth();
  if (state.status !== 'authenticated') return null;
  const hasScreens = visibleItems(state.user.permissions).some(
    (item) => item.route !== AppRoutes.Dashboard,
  );

  return (
    <Stack spacing={4}>
      <Hero name={state.user.displayName} />
      <DashboardCards />
      {!hasScreens && <Typography color="text.secondary">{Messages.noShortcuts}</Typography>}
      <DashboardDetails />
    </Stack>
  );
}
