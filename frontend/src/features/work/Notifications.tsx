import { Notifications } from '@mui/icons-material';
import { Badge, Chip, IconButton, List, ListItemButton, ListItemText, Paper } from '@mui/material';
import { Link } from 'react-router';
import { EmptyState } from '@/shared/components/EmptyState';
import { Pager } from '@/shared/components/Pager';
import { usePaged } from '@/shared/usePaged';
import { useAct, useApi } from './data';
import { ActButton, Loaded, Page } from './kit';

interface Item {
  id: string;
  title: string;
  link: string;
  atUtc: string;
  isRead: boolean;
}

interface NotificationList {
  unread: number;
  items: Item[];
}

export function NotificationBell(): React.JSX.Element {
  const list = useApi<NotificationList>('/notifications');
  return (
    <IconButton component={Link} to="/notifications" aria-label="Notifications" color="inherit">
      <Badge badgeContent={list.data?.unread ?? 0} color="error">
        <Notifications />
      </Badge>
    </IconButton>
  );
}

const whenOf = (atUtc: string): string =>
  new Date(atUtc).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' });

/** The whole row opens what it is about, and marks it read. */
function Entry({ item }: { item: Item }): React.JSX.Element {
  const act = useAct({ silent: true });
  const read = (): void => {
    if (!item.isRead) act.mutate({ path: `/notifications/read?id=${item.id}`, method: 'POST' });
  };
  return (
    <ListItemButton component={Link} to={item.link} onClick={read} divider>
      <ListItemText
        primary={item.title}
        secondary={whenOf(item.atUtc)}
        slotProps={{ primary: { sx: { fontWeight: item.isRead ? 400 : 700 } } }}
      />
      {!item.isRead && <Chip size="small" color="primary" label="New" />}
    </ListItemButton>
  );
}

function Entries({ items }: { items: Item[] }): React.JSX.Element {
  const paged = usePaged(items);
  if (items.length === 0) return <EmptyState text="No notifications yet." />;
  return (
    <Paper variant="outlined">
      <List disablePadding aria-label="Notifications">
        {paged.shown.map((item) => (
          <Entry key={item.id} item={item} />
        ))}
      </List>
      <Pager {...paged.pager} />
    </Paper>
  );
}

export function NotificationsPage(): React.JSX.Element {
  const list = useApi<NotificationList>('/notifications');
  const readAll = (list.data?.unread ?? 0) > 0 && (
    <ActButton label="Mark all as read" call={{ path: '/notifications/read', method: 'POST' }} />
  );
  return (
    <Page title="Notifications" actions={readAll}>
      <Loaded query={list}>{(data) => <Entries items={data.items} />}</Loaded>
    </Page>
  );
}
