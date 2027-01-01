import { Chip, List, ListItem, ListItemText } from '@mui/material';
import { Link } from 'react-router';
import { useApi } from './data';
import { Loaded, Page } from './kit';

interface Step {
  label: string;
  done: boolean;
  link: string;
}

function StepRow({ step }: { step: Step }): React.JSX.Element {
  const state = (
    <Chip
      size="small"
      color={step.done ? 'success' : 'default'}
      label={step.done ? 'Done' : 'To do'}
    />
  );
  return (
    <ListItem divider secondaryAction={state}>
      <ListItemText primary={<Link to={step.link}>{step.label}</Link>} />
    </ListItem>
  );
}

export function SetupPage(): React.JSX.Element {
  const steps = useApi<Step[]>('/overview/setup');
  return (
    <Page title="Setup checklist">
      <Loaded query={steps}>
        {(rows) => (
          <List>
            {rows.map((step) => (
              <StepRow key={step.label} step={step} />
            ))}
          </List>
        )}
      </Loaded>
    </Page>
  );
}
