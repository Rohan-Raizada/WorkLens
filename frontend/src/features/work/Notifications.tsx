import { Badge, Chip, IconButton, List, ListItem, ListItemText, Typography } from '@mui/material';
import { Notifications } from '@mui/icons-material';
import { Link } from 'react-router';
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

function Entry({ item }: { item: Item }): React.JSX.Element {
  const act = useAct();
  const read = (): void => {
    act.mutate({ path: `/notifications/read?id=${item.id}`, method: 'POST' });
  };
  const badge = !item.isRead && <Chip size="small" color="primary" label="New" />;
  return (
    <ListItem divider secondaryAction={badge}>
      <ListItemText
        primary={
          <Link to={item.link} onClick={read}>
            {item.title}
          </Link>
        }
        secondary={new Date(item.atUtc).toLocaleString()}
      />
    </ListItem>
  );
}

export function NotificationsPage(): React.JSX.Element {
  const list = useApi<NotificationList>('/notifications');
  const readAll = (
    <ActButton label="Mark all as read" call={{ path: '/notifications/read', method: 'POST' }} />
  );
  return (
    <Page title="Notifications" actions={readAll}>
      <Loaded query={list}>
        {(data) => (
          <List>
            {data.items.length === 0 && (
              <Typography color="text.secondary">No notifications yet.</Typography>
            )}
            {data.items.map((item) => (
              <Entry key={item.id} item={item} />
            ))}
          </List>
        )}
      </Loaded>
    </Page>
  );
}
