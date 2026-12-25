import { List, ListItem, ListItemText, Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { listHistory, type HistoryEntry } from '@/features/projects/projectsApi';
import { ProjectMessages } from '@/shared/constants/projectMessages';

const titleOf = (entry: HistoryEntry): string =>
  `${ProjectMessages.statuses[entry.fromStatus]} → ${ProjectMessages.statuses[entry.toStatus]}`;

const detailOf = (entry: HistoryEntry): string =>
  [entry.changedByName, new Date(entry.changedUtc).toLocaleString(), entry.reason]
    .filter(Boolean)
    .join(' · ');

export function StatusHistory({ projectId }: { projectId: string }): React.JSX.Element {
  const history = useQuery({
    queryKey: ['projects', projectId, 'history'],
    queryFn: () => listHistory(projectId),
  });
  const entries = history.data ?? [];
  return (
    <Stack spacing={1}>
      <Typography variant="h6" component="h2">
        {ProjectMessages.history}
      </Typography>
      {entries.length === 0 && (
        <Typography color="text.secondary">{ProjectMessages.noHistory}</Typography>
      )}
      <List dense>
        {entries.map((entry) => (
          <ListItem key={entry.changedUtc} disableGutters>
            <ListItemText primary={titleOf(entry)} secondary={detailOf(entry)} />
          </ListItem>
        ))}
      </List>
    </Stack>
  );
}
