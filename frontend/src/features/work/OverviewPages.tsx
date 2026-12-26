import {
  Badge,
  Box,
  Button,
  Card,
  CardActionArea,
  CardContent,
  Chip,
  IconButton,
  List,
  ListItem,
  ListItemText,
  Stack,
  Switch,
  Typography,
} from '@mui/material';
import { Notifications } from '@mui/icons-material';
import { useState } from 'react';
import { Link } from 'react-router';
import { ActButton, DataTable, Input, Loaded, Page, useAct, useApi } from './kit';

interface NotificationList {
  unread: number;
  items: { id: string; title: string; link: string; atUtc: string; isRead: boolean }[];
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

export function NotificationsPage(): React.JSX.Element {
  const list = useApi<NotificationList>('/notifications');
  const act = useAct();
  return (
    <Page
      title="Notifications"
      actions={
        <ActButton
          label="Mark all as read"
          call={{ path: '/notifications/read', method: 'POST' }}
        />
      }
    >
      <Loaded query={list}>
        {(data) => (
          <List>
            {data.items.length === 0 && (
              <Typography color="text.secondary">No notifications yet.</Typography>
            )}
            {data.items.map((item) => (
              <ListItem
                key={item.id}
                divider
                secondaryAction={!item.isRead && <Chip size="small" color="primary" label="New" />}
              >
                <ListItemText
                  primary={
                    <Link
                      to={item.link}
                      onClick={() =>
                        act.mutate({ path: `/notifications/read?id=${item.id}`, method: 'POST' })
                      }
                    >
                      {item.title}
                    </Link>
                  }
                  secondary={new Date(item.atUtc).toLocaleString()}
                />
              </ListItem>
            ))}
          </List>
        )}
      </Loaded>
    </Page>
  );
}

export function DashboardCards(): React.JSX.Element {
  const cards = useApi<{ label: string; value: string; link: string }[]>('/overview/dashboard');
  return (
    <Box
      sx={{ display: 'grid', gap: 2, gridTemplateColumns: 'repeat(auto-fill, minmax(200px, 1fr))' }}
    >
      {cards.data?.map((card) => (
        <Card key={card.label} variant="outlined">
          <CardActionArea component={Link} to={card.link}>
            <CardContent>
              <Typography color="text.secondary">{card.label}</Typography>
              <Typography variant="h5">{card.value}</Typography>
            </CardContent>
          </CardActionArea>
        </Card>
      ))}
    </Box>
  );
}

interface AuditRow {
  id: string;
  atUtc: string;
  actor: string;
  entity: string;
  action: string;
  oldValues: string | null;
  newValues: string | null;
}

export function AuditPage(): React.JSX.Element {
  const [page, setPage] = useState(1);
  const [entity, setEntity] = useState('');
  const audit = useApi<{ totalCount: number; items: AuditRow[] }>(
    `/overview/audit?page=${page}&entity=${encodeURIComponent(entity)}`,
  );
  const clip = (value: string | null): string => (value ?? '').slice(0, 160);
  return (
    <Page title="Audit log">
      <Stack direction="row">
        <Input
          field={{ name: 'entity', label: 'Record type, e.g. Employee' }}
          value={entity}
          onChange={(value) => {
            setEntity(value);
            setPage(1);
          }}
        />
      </Stack>
      <Loaded query={audit}>
        {(data) => (
          <>
            <DataTable
              label="Audit log"
              rows={data.items}
              columns={[
                ['When', (row) => new Date(row.atUtc).toLocaleString()],
                ['Who', (row) => row.actor],
                ['Record', (row) => row.entity],
                ['Action', (row) => row.action],
                ['Before', (row) => clip(row.oldValues)],
                ['After', (row) => clip(row.newValues)],
              ]}
            />
            <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
              <Button disabled={page === 1} onClick={() => setPage(page - 1)}>
                Previous
              </Button>
              <Typography>{`Page ${page} · ${data.totalCount} entries`}</Typography>
              <Button disabled={page * 50 >= data.totalCount} onClick={() => setPage(page + 1)}>
                Next
              </Button>
            </Stack>
          </>
        )}
      </Loaded>
    </Page>
  );
}

export function SetupPage(): React.JSX.Element {
  const steps = useApi<{ label: string; done: boolean; link: string }[]>('/overview/setup');
  const switches = useApi<{ key: string; label: string; enabled: boolean }[]>('/overview/switches');
  const act = useAct();
  return (
    <Page title="Setup checklist">
      <Loaded query={steps}>
        {(rows) => (
          <List>
            {rows.map((step) => (
              <ListItem
                key={step.label}
                divider
                secondaryAction={
                  <Chip
                    size="small"
                    color={step.done ? 'success' : 'default'}
                    label={step.done ? 'Done' : 'To do'}
                  />
                }
              >
                <ListItemText primary={<Link to={step.link}>{step.label}</Link>} />
              </ListItem>
            ))}
          </List>
        )}
      </Loaded>
      <Typography variant="h6">Features</Typography>
      <Loaded query={switches}>
        {(rows) => (
          <List>
            {rows.map((item) => (
              <ListItem
                key={item.key}
                divider
                secondaryAction={
                  <Switch
                    checked={item.enabled}
                    slotProps={{ input: { 'aria-label': item.label } }}
                    onChange={() =>
                      act.mutate({
                        path: `/overview/switches/${item.key}`,
                        method: 'PUT',
                        body: { enabled: !item.enabled },
                      })
                    }
                  />
                }
              >
                <ListItemText primary={item.label} />
              </ListItem>
            ))}
          </List>
        )}
      </Loaded>
    </Page>
  );
}
