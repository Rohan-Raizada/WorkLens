import { LinearProgress, Stack, Typography } from '@mui/material';
import { useApi } from './data';

interface Progress {
  tasks: number;
  completed: number;
  blocked: number;
  estimateHours: number;
  actualHours: number;
  percentComplete: number;
}

export function ProjectProgress({ projectId }: { projectId: string }): React.JSX.Element | null {
  const progress = useApi<Progress>(`/insights/projects/${projectId}`);
  const data = progress.data;
  if (data === undefined || typeof data.percentComplete !== 'number') return null;
  return (
    <Stack spacing={1}>
      <Typography variant="h6">Progress and effort</Typography>
      <LinearProgress
        variant="determinate"
        value={data.percentComplete}
        aria-label="Tasks completed"
      />
      <Typography>
        {`${String(data.completed)} of ${String(data.tasks)} tasks completed, ${String(data.blocked)} blocked`}
      </Typography>
      <Typography color="text.secondary">
        {`Logged ${String(data.actualHours)} h against ${String(data.estimateHours)} h estimated`}
      </Typography>
    </Stack>
  );
}
