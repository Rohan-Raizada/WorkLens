import { Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { listHistory, type HistoryEntry } from '@/features/projects/projectsApi';
import { DataTable, type Column } from '@/features/work/DataTable';
import { ProjectMessages } from '@/shared/constants/projectMessages';

const COLUMNS: Column<HistoryEntry>[] = [
  [
    ProjectMessages.change,
    (entry) =>
      `${ProjectMessages.statuses[entry.fromStatus]} → ${ProjectMessages.statuses[entry.toStatus]}`,
  ],
  [ProjectMessages.changedBy, (entry) => entry.changedByName],
  [ProjectMessages.changedAt, (entry) => new Date(entry.changedUtc).toLocaleString()],
  [ProjectMessages.reason, (entry) => entry.reason ?? '—'],
];

export function StatusHistory({ projectId }: { projectId: string }): React.JSX.Element {
  const history = useQuery({
    queryKey: ['projects', projectId, 'history'],
    queryFn: () => listHistory(projectId),
  });
  return (
    <Stack spacing={1}>
      <Typography variant="h6" component="h2">
        {ProjectMessages.history}
      </Typography>
      <DataTable
        label={ProjectMessages.history}
        columns={COLUMNS}
        rows={history.data ?? []}
        emptyText={ProjectMessages.noHistory}
        isShort
      />
    </Stack>
  );
}
