import { Chip, List, ListItemButton, ListItemText } from '@mui/material';
import { Link } from 'react-router';
import { EmptyState } from '@/shared/components/EmptyState';

export interface DueTask {
  id: string;
  key: string;
  title: string;
  dueDate: string | null;
  overdue: boolean;
}

function Task({ task }: { task: DueTask }): React.JSX.Element {
  const due = task.dueDate === null ? 'No due date' : `Due ${task.dueDate}`;
  return (
    <ListItemButton component={Link} to={`/tasks/${task.id}`} sx={{ borderRadius: 2, gap: 2 }}>
      <Chip size="small" variant="outlined" label={task.key} />
      <ListItemText primary={task.title} secondary={due} />
      {task.overdue && <Chip size="small" color="error" label="Overdue" />}
    </ListItemButton>
  );
}

export function NextTasks({ tasks }: { tasks: DueTask[] }): React.JSX.Element {
  if (tasks.length === 0) return <EmptyState text="No open tasks are assigned to you." />;
  return (
    <List aria-label="My next tasks" disablePadding>
      {tasks.map((task) => (
        <Task key={task.id} task={task} />
      ))}
    </List>
  );
}
