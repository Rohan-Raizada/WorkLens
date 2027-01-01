import { Box, Fade, Stack, Typography } from '@mui/material';
import type { ReactNode } from 'react';
import { BrandMark } from '@/shared/components/BrandMark';
import { BrandPanel } from '@/shared/components/BrandPanel';
import { ColorModeToggle } from '@/shared/components/ColorModeToggle';
import { Messages } from '@/shared/constants/messages';

interface AuthLayoutProps {
  title: string;
  subtitle: string;
  children: ReactNode;
}

function Heading({ title, subtitle }: Omit<AuthLayoutProps, 'children'>): React.JSX.Element {
  return (
    <>
      <Stack direction="row" spacing={1.5} sx={{ alignItems: 'center', mb: 5 }}>
        <BrandMark />
        <Typography variant="h6" component="h1">
          {Messages.appName}
        </Typography>
      </Stack>
      <Typography variant="h4" component="h2" gutterBottom>
        {title}
      </Typography>
      <Typography color="text.secondary" sx={{ mb: 2 }}>
        {subtitle}
      </Typography>
    </>
  );
}

/** Layout for the pages shown before the app shell. */
export function AuthLayout({ title, subtitle, children }: AuthLayoutProps): React.JSX.Element {
  return (
    <Box sx={{ minHeight: '100vh', display: 'grid', gridTemplateColumns: { md: '1.1fr 1fr' } }}>
      <BrandPanel />
      <Box component="main" sx={{ display: 'grid', placeItems: 'center', p: 3 }}>
        <Box sx={{ position: 'absolute', top: 16, right: 16 }}>
          <ColorModeToggle />
        </Box>
        <Fade in appear timeout={500}>
          <Box sx={{ width: '100%', maxWidth: 400 }}>
            <Heading title={title} subtitle={subtitle} />
            {children}
          </Box>
        </Fade>
      </Box>
    </Box>
  );
}
