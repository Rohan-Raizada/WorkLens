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

function Brand({ isCompact = false }: { isCompact?: boolean }): React.JSX.Element {
  const markRole = isCompact ? { role: 'img', 'aria-label': Messages.appName } : {};
  const layout = { alignItems: 'center', justifyContent: isCompact ? 'center' : 'flex-start' };
  return (
    <Stack direction="row" spacing={1.5} sx={{ ...layout, px: isCompact ? 0 : 2.25, height: 64 }}>
      <Box {...markRole} sx={{ display: 'flex', flexShrink: 0 }}>
        <BrandMark />
      </Box>
      {!isCompact && (
        <Typography variant="h6" component="p">
          {Messages.appName}
        </Typography>
      )}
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
  // A scrollbar would push the collapsed icons off centre.
  const width = menu.isCompact ? compactWidth : fullWidth;
  return (
    <Box
      component="nav"
      aria-label={Messages.mainNavigation}
      sx={{ ...railStyle, width, scrollbarWidth: menu.isCompact ? 'none' : 'thin' }}
    >
      <Brand isCompact={menu.isCompact} />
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
