import { Box, Drawer, Stack, Typography } from '@mui/material';
import type { ShellMenu } from '@/app/shellMenu';
import { SideNav } from '@/app/SideNav';
import { BrandMark } from '@/shared/components/BrandMark';
import { Messages } from '@/shared/constants/messages';

const fullWidth = 256;
const compactWidth = 72;

interface SidebarProps {
  permissions: readonly string[];
  menu: ShellMenu;
}

function Brand(): React.JSX.Element {
  return (
    <Stack direction="row" spacing={1.5} sx={{ alignItems: 'center', px: 2, height: 64 }}>
      <BrandMark />
      <Typography variant="h6" component="p">
        {Messages.appName}
      </Typography>
    </Stack>
  );
}

const railStyle = {
  display: { xs: 'none', md: 'block' },
  flexShrink: 0,
  position: 'sticky',
  top: 0,
  height: '100vh',
  overflowY: 'auto',
  overflowX: 'hidden',
  borderRight: 1,
  borderColor: 'divider',
  bgcolor: 'background.paper',
  transition: 'width .25s ease',
} as const;

function Rail({ permissions, menu }: SidebarProps): React.JSX.Element {
  const width = menu.isCompact ? compactWidth : fullWidth;
  return (
    <Box component="nav" aria-label={Messages.mainNavigation} sx={{ ...railStyle, width }}>
      <Brand />
      <SideNav permissions={permissions} isCompact={menu.isCompact} />
    </Box>
  );
}

/** A fixed rail on wide screens and a slide-in drawer on narrow ones. */
export function Sidebar({ permissions, menu }: SidebarProps): React.JSX.Element {
  return (
    <>
      <Rail permissions={permissions} menu={menu} />
      <Drawer open={menu.isDrawerOpen} onClose={menu.closeDrawer} sx={{ display: { md: 'none' } }}>
        <Box component="nav" aria-label={Messages.mainNavigation} sx={{ width: fullWidth }}>
          <Brand />
          <SideNav permissions={permissions} onNavigate={menu.closeDrawer} />
        </Box>
      </Drawer>
    </>
  );
}
