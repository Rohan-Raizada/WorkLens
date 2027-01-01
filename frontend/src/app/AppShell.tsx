import { Box, Fade, Link } from '@mui/material';
import { useState } from 'react';
import { Outlet, useLocation } from 'react-router';
import { AppHeader } from '@/app/AppHeader';
import type { ShellMenu } from '@/app/shellMenu';
import { Sidebar } from '@/app/Sidebar';
import { useAuth } from '@/features/auth/AuthContext';
import { Messages } from '@/shared/constants/messages';

const contentId = 'content';

const skipLinkStyle = {
  position: 'absolute',
  left: -9999,
  '&:focus': { left: 8, top: 8, zIndex: 'tooltip', bgcolor: 'background.paper', p: 1 },
} as const;

function PageContent(): React.JSX.Element {
  const { pathname } = useLocation();
  return (
    <Box
      component="main"
      id={contentId}
      sx={{ flexGrow: 1, p: { xs: 2, md: 4 }, maxWidth: 1200, width: '100%', mx: 'auto' }}
    >
      {/* The key restarts the fade on every navigation. */}
      <Fade in appear key={pathname} timeout={350}>
        <Box>
          <Outlet />
        </Box>
      </Fade>
    </Box>
  );
}

function useShellMenu(): ShellMenu {
  const [isCompact, setIsCompact] = useState(false);
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);
  return {
    isCompact,
    isDrawerOpen,
    openDrawer: () => {
      setIsDrawerOpen(true);
    },
    closeDrawer: () => {
      setIsDrawerOpen(false);
    },
    toggleCompact: () => {
      setIsCompact(!isCompact);
    },
  };
}

/** Layout for every signed-in page. With a temporary password the menu is withheld. */
export function AppShell(): React.JSX.Element | null {
  const { state } = useAuth();
  const menu = useShellMenu();
  if (state.status !== 'authenticated') return null;
  const { user } = state;

  return (
    <Box sx={{ minHeight: '100vh', display: 'flex' }}>
      <Link href={`#${contentId}`} sx={skipLinkStyle}>
        {Messages.skipToContent}
      </Link>
      {!user.mustChangePassword && <Sidebar permissions={user.permissions} menu={menu} />}
      <Box sx={{ flexGrow: 1, minWidth: 0, display: 'flex', flexDirection: 'column' }}>
        <AppHeader user={user} menu={menu} />
        <PageContent />
      </Box>
    </Box>
  );
}
