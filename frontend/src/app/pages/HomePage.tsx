import { ArrowForward } from '@mui/icons-material';
import { Box, Card, CardActionArea, Grow, Stack, Typography } from '@mui/material';
import { Link } from 'react-router';
import { visibleItems, type NavigationItem } from '@/app/navigation.config';
import { navigationIcons } from '@/app/navigation.icons';
import { greetingFor } from '@/app/pages/greeting';
import { useAuth } from '@/features/auth/AuthContext';
import { DashboardCards } from '@/features/work/DashboardCards';
import { DashboardDetails } from '@/features/work/DashboardDetails';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { Messages } from '@/shared/constants/messages';
import { brandGradient, softShadow } from '@/shared/theme/theme';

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

const cardStyle = {
  height: '100%',
  transition: 'transform .2s, box-shadow .2s, border-color .2s',
  '&:hover, &:focus-within': {
    transform: 'translateY(-4px)',
    boxShadow: softShadow,
    borderColor: 'primary.main',
  },
} as const;

function Shortcut({ item, index }: { item: NavigationItem; index: number }): React.JSX.Element {
  const Icon = navigationIcons[item.route];
  return (
    <Grow in appear timeout={300 + index * 80}>
      <Card variant="outlined" sx={cardStyle}>
        <CardActionArea component={Link} to={item.route} sx={{ p: 2.5, height: '100%' }}>
          <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
            <Box
              sx={{
                display: 'flex',
                p: 1.25,
                borderRadius: 2,
                bgcolor: 'action.hover',
                color: 'primary.main',
              }}
            >
              {Icon && <Icon />}
            </Box>
            <Typography variant="subtitle1" sx={{ flexGrow: 1, fontWeight: 600 }}>
              {item.label}
            </Typography>
            <ArrowForward fontSize="small" color="action" />
          </Stack>
        </CardActionArea>
      </Card>
    </Grow>
  );
}

function Shortcuts({ items }: { items: NavigationItem[] }): React.JSX.Element {
  if (items.length === 0) {
    return <Typography color="text.secondary">{Messages.noShortcuts}</Typography>;
  }
  return (
    <Box component="section" aria-labelledby="shortcuts-title">
      <Typography variant="h6" component="h2" id="shortcuts-title" sx={{ mb: 2 }}>
        {Messages.jumpTo}
      </Typography>
      <Box
        sx={{
          display: 'grid',
          gap: 2,
          gridTemplateColumns: 'repeat(auto-fill, minmax(230px, 1fr))',
        }}
      >
        {items.map((item, index) => (
          <Shortcut key={item.route} item={item} index={index} />
        ))}
      </Box>
    </Box>
  );
}

export function HomePage(): React.JSX.Element | null {
  const { state } = useAuth();
  if (state.status !== 'authenticated') return null;
  const shortcuts = visibleItems(state.user.permissions).filter(
    (item) => item.route !== AppRoutes.Dashboard,
  );

  return (
    <Stack spacing={4}>
      <Hero name={state.user.displayName} />
      <DashboardCards />
      <DashboardDetails />
      <Shortcuts items={shortcuts} />
    </Stack>
  );
}
