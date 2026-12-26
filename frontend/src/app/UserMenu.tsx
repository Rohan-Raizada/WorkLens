import { LockResetOutlined, LogoutOutlined } from '@mui/icons-material';
import {
  Avatar,
  Box,
  Button,
  Divider,
  ListItemIcon,
  Menu,
  MenuItem,
  Typography,
} from '@mui/material';
import { useState } from 'react';
import { Link } from 'react-router';
import { useAuth } from '@/features/auth/AuthContext';
import type { CurrentUser } from '@/features/auth/authTypes';
import { usePhoto } from '@/features/work/usePhoto';
import { ProfileMessages } from '@/shared/constants/profileMessages';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { Messages } from '@/shared/constants/messages';

const initialsOf = (name: string): string =>
  name
    .split(' ')
    .map((part) => part.charAt(0))
    .join('')
    .slice(0, 2)
    .toUpperCase();

function Identity({ user }: { user: CurrentUser }): React.JSX.Element {
  return (
    <Box sx={{ px: 2, py: 1 }}>
      <Typography variant="subtitle2">{user.displayName}</Typography>
      <Typography variant="body2" color="text.secondary">
        {user.email}
      </Typography>
    </Box>
  );
}

interface MenuProps {
  user: CurrentUser;
  anchor: HTMLElement | null;
  onClose: () => void;
}

function AccountMenu({ user, anchor, onClose }: MenuProps): React.JSX.Element {
  const { signOut } = useAuth();
  return (
    <Menu anchorEl={anchor} open={anchor !== null} onClose={onClose}>
      <Identity user={user} />
      <Divider />
      <MenuItem component={Link} to={AppRoutes.Profile} onClick={onClose}>
        {ProfileMessages.title}
      </MenuItem>
      <MenuItem component={Link} to={AppRoutes.PasswordChange} onClick={onClose}>
        <ListItemIcon>
          <LockResetOutlined fontSize="small" />
        </ListItemIcon>
        {Messages.changePassword}
      </MenuItem>
      <MenuItem onClick={() => void signOut()}>
        <ListItemIcon>
          <LogoutOutlined fontSize="small" />
        </ListItemIcon>
        {Messages.signOut}
      </MenuItem>
    </Menu>
  );
}

const avatarStyle = { width: 32, height: 32, bgcolor: 'primary.main', fontSize: 'small' } as const;

function UserAvatar({ user }: { user: CurrentUser }): React.JSX.Element {
  const photo = usePhoto(user.id);
  return (
    <Avatar aria-hidden sx={avatarStyle} {...(photo ? { src: photo } : {})}>
      {initialsOf(user.displayName)}
    </Avatar>
  );
}

export function UserMenu({ user }: { user: CurrentUser }): React.JSX.Element {
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const avatar = <UserAvatar user={user} />;

  return (
    <>
      <Button
        color="inherit"
        startIcon={avatar}
        onClick={(e) => {
          setAnchor(e.currentTarget);
        }}
      >
        {user.displayName}
      </Button>
      <AccountMenu
        user={user}
        anchor={anchor}
        onClose={() => {
          setAnchor(null);
        }}
      />
    </>
  );
}
