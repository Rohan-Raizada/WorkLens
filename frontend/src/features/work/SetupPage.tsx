import { Chip, List, ListItem, ListItemText, Switch, Typography } from '@mui/material';
import { Link } from 'react-router';
import { useAct, useApi } from './data';
import { Loaded, Page } from './kit';

interface Step {
  label: string;
  done: boolean;
  link: string;
}

interface Feature {
  key: string;
  label: string;
  enabled: boolean;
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

function FeatureRow({ item }: { item: Feature }): React.JSX.Element {
  const act = useAct();
  const toggle = (): void => {
    act.mutate({
      path: `/overview/switches/${item.key}`,
      method: 'PUT',
      body: { enabled: !item.enabled },
    });
  };
  const control = (
    <Switch
      checked={item.enabled}
      slotProps={{ input: { 'aria-label': item.label } }}
      onChange={toggle}
    />
  );
  return (
    <ListItem divider secondaryAction={control}>
      <ListItemText primary={item.label} />
    </ListItem>
  );
}

export function SetupPage(): React.JSX.Element {
  const steps = useApi<Step[]>('/overview/setup');
  const features = useApi<Feature[]>('/overview/switches');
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
      <Typography variant="h6">Features</Typography>
      <Loaded query={features}>
        {(rows) => (
          <List>
            {rows.map((item) => (
              <FeatureRow key={item.key} item={item} />
            ))}
          </List>
        )}
      </Loaded>
    </Page>
  );
}
