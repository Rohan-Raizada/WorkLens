import {
  ConstructionOutlined,
  LockOutlined,
  SearchOffOutlined,
  TimerOffOutlined,
} from '@mui/icons-material';
import { Box, Button, Typography } from '@mui/material';
import type { ReactNode } from 'react';
import { Link, useSearchParams } from 'react-router';
import { AuthLayout } from '@/shared/components/AuthLayout';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { Messages } from '@/shared/constants/messages';

interface StatusProps {
  icon: ReactNode;
  title: string;
  detail?: string;
}

function StatusContent({ icon, title, detail }: StatusProps): React.JSX.Element {
  return (
    <Box sx={{ textAlign: 'center', maxWidth: 440, mx: 'auto', py: 8 }}>
      <Box
        sx={{
          display: 'inline-flex',
          p: 3,
          mb: 2,
          borderRadius: '50%',
          bgcolor: 'action.hover',
          color: 'primary.main',
          fontSize: 40,
        }}
      >
        {icon}
      </Box>
      <Typography variant="h5" component="h1" gutterBottom>
        {title}
      </Typography>
      <Typography color="text.secondary" sx={{ mb: 3 }}>
        {detail}
      </Typography>
      <Button component={Link} to={AppRoutes.Dashboard} variant="outlined">
        {Messages.goHome}
      </Button>
    </Box>
  );
}

export const ForbiddenPage = (): React.JSX.Element => (
  <StatusContent
    icon={<LockOutlined fontSize="inherit" />}
    title={Messages.accessDenied}
    detail={Messages.accessDeniedDetail}
  />
);

export const NotFoundPage = (): React.JSX.Element => (
  <StatusContent icon={<SearchOffOutlined fontSize="inherit" />} title={Messages.notFound} />
);

export const PlaceholderPage = ({ title }: { title: string }): React.JSX.Element => (
  <StatusContent
    icon={<ConstructionOutlined fontSize="inherit" />}
    title={title}
    detail={Messages.comingSoon}
  />
);

export function SessionExpiredPage(): React.JSX.Element {
  const [query] = useSearchParams();
  const target = `${AppRoutes.Login}?${query.toString()}`;
  return (
    <AuthLayout title={Messages.sessionExpired} subtitle={Messages.sessionExpiredDetail}>
      <Button
        component={Link}
        to={target}
        variant="contained"
        size="large"
        fullWidth
        startIcon={<TimerOffOutlined />}
      >
        {Messages.signInAgain}
      </Button>
    </AuthLayout>
  );
}
