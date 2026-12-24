import {
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  ListSubheader,
  Tooltip,
} from '@mui/material';
import { NavLink, useLocation } from 'react-router';
import { visibleItems, type NavigationItem } from '@/app/navigation.config';
import { navigationIcons } from '@/app/navigation.icons';

const groups = [undefined, 'People', 'Admin'] as const;

interface NavProps {
  permissions: readonly string[];
  isCompact?: boolean;
  onNavigate?: () => void;
}

const entryStyle = {
  borderRadius: 2,
  mb: 0.5,
  transition: 'background-color .2s, transform .2s',
  '&:hover': { transform: 'translateX(2px)' },
  '&.Mui-selected': { color: 'primary.main', fontWeight: 600 },
} as const;

function NavEntry(
  props: Omit<NavProps, 'permissions'> & { item: NavigationItem },
): React.JSX.Element {
  const { item, isCompact = false } = props;
  const { pathname } = useLocation();
  const Icon = navigationIcons[item.route];

  return (
    <Tooltip title={isCompact ? item.label : ''} placement="right">
      <ListItemButton
        component={NavLink}
        to={item.route}
        selected={pathname === item.route}
        onClick={props.onNavigate}
        sx={entryStyle}
      >
        <ListItemIcon sx={{ minWidth: 40, color: 'inherit' }}>
          {Icon && <Icon fontSize="small" />}
        </ListItemIcon>
        <ListItemText
          primary={item.label}
          sx={{ opacity: isCompact ? 0 : 1, whiteSpace: 'nowrap' }}
        />
      </ListItemButton>
    </Tooltip>
  );
}

export function SideNav({ permissions, ...entryProps }: NavProps): React.JSX.Element {
  const items = visibleItems(permissions);
  return (
    <>
      {groups.map((group) => {
        const members = items.filter((item) => item.group === group);
        if (members.length === 0) return null;
        const heading = group && (
          <ListSubheader sx={{ bgcolor: 'transparent', opacity: entryProps.isCompact ? 0 : 1 }}>
            {group}
          </ListSubheader>
        );
        return (
          <List key={group ?? 'main'} dense subheader={heading} sx={{ px: 1.5 }}>
            {members.map((item) => (
              <NavEntry key={item.route} item={item} {...entryProps} />
            ))}
          </List>
        );
      })}
    </>
  );
}
