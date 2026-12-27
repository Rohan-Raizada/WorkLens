import {
  Divider,
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  ListSubheader,
  Tooltip,
} from '@mui/material';
import { NavLink, useLocation } from 'react-router';
import { visibleItems, type NavigationItem } from '@/app/navigation.config';
import { useHiddenRoutes } from '@/features/work/useHiddenRoutes';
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

const compactEntryStyle = {
  ...entryStyle,
  justifyContent: 'center',
  px: 0,
  minHeight: 40,
  '&:hover': {},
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
        aria-label={isCompact ? item.label : undefined}
        sx={isCompact ? compactEntryStyle : entryStyle}
      >
        <ListItemIcon sx={{ minWidth: isCompact ? 0 : 40, color: 'inherit' }}>
          {Icon && <Icon fontSize="small" />}
        </ListItemIcon>
        {!isCompact && <ListItemText primary={item.label} sx={{ whiteSpace: 'nowrap' }} />}
      </ListItemButton>
    </Tooltip>
  );
}

/** A heading when there is room for one, otherwise a line between the groups. */
function GroupLabel({ name, isCompact }: { name: string; isCompact: boolean }): React.JSX.Element {
  if (isCompact) return <Divider component="li" sx={{ mb: 1 }} />;
  return <ListSubheader sx={{ bgcolor: 'transparent' }}>{name}</ListSubheader>;
}

export function SideNav({ permissions, ...entryProps }: NavProps): React.JSX.Element {
  const hidden = useHiddenRoutes(permissions);
  const items = visibleItems(permissions).filter((item) => !hidden.includes(item.route));
  const { isCompact = false } = entryProps;
  return (
    <>
      {groups.map((group) => {
        const members = items.filter((item) => item.group === group);
        if (members.length === 0) return null;
        const heading = group && <GroupLabel name={group} isCompact={isCompact} />;
        return (
          <List key={group ?? 'main'} dense subheader={heading} sx={{ px: isCompact ? 1 : 1.5 }}>
            {members.map((item) => (
              <NavEntry key={item.route} item={item} {...entryProps} />
            ))}
          </List>
        );
      })}
    </>
  );
}
