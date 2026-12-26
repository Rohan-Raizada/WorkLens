import { Menu as MenuIcon, MenuOpen } from '@mui/icons-material';
import { AppBar, Box, Button, IconButton, Toolbar, Typography } from '@mui/material';
import type { ShellMenu } from '@/app/shellMenu';
import { UserMenu } from '@/app/UserMenu';
import { NotificationBell } from '@/features/work/Notifications';
import { useAuth } from '@/features/auth/AuthContext';
import type { CurrentUser } from '@/features/auth/authTypes';
import { BrandMark } from '@/shared/components/BrandMark';
import { ColorModeToggle } from '@/shared/components/ColorModeToggle';
import { Messages } from '@/shared/constants/messages';

interface AppHeaderProps {
  user: CurrentUser;
  menu: ShellMenu;
}

function MenuButtons({ menu }: { menu: ShellMenu }): React.JSX.Element {
  return (
    <>
      <IconButton
        aria-label={Messages.openMenu}
        onClick={menu.openDrawer}
        sx={{ display: { md: 'none' } }}
      >
        <MenuIcon />
      </IconButton>
      <IconButton
        aria-label={Messages.toggleSidebar}
        onClick={menu.toggleCompact}
        sx={{ display: { xs: 'none', md: 'inline-flex' } }}
      >
        <MenuOpen />
      </IconButton>
    </>
  );
}

function ForcedActions(): React.JSX.Element {
  const { signOut } = useAuth();
  return (
    <Button color="inherit" onClick={() => void signOut()}>
      {Messages.signOut}
    </Button>
  );
}

function AccountActions({ user }: { user: CurrentUser }): React.JSX.Element {
  return (
    <>
      <NotificationBell />
      <UserMenu user={user} />
    </>
  );
}

export function AppHeader({ user, menu }: AppHeaderProps): React.JSX.Element {
  const isForced = user.mustChangePassword;
  return (
    <AppBar
      position="sticky"
      color="transparent"
      elevation={0}
      sx={{ backdropFilter: 'blur(12px)', borderBottom: 1, borderColor: 'divider' }}
    >
      <Toolbar sx={{ gap: 1 }}>
        {!isForced && <MenuButtons menu={menu} />}
        {isForced && (
          <>
            <BrandMark />
            <Typography variant="h6" component="p">
              {Messages.appName}
            </Typography>
          </>
        )}
        <Box sx={{ flexGrow: 1 }} />
        <ColorModeToggle />
        {isForced ? <ForcedActions /> : <AccountActions user={user} />}
      </Toolbar>
    </AppBar>
  );
}
