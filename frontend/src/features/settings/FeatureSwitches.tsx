import { List, ListItem, ListItemText, Paper, Switch, Typography } from '@mui/material';
import { useAct, useApi } from '@/features/work/data';

interface Feature {
  key: string;
  label: string;
  enabled: boolean;
}

function FeatureRow({ item }: { item: Feature }): React.JSX.Element {
  const act = useAct({ showError: true });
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

/** Turns whole features on and off; each change is saved at once. */
export function FeatureSwitches(): React.JSX.Element | null {
  const features = useApi<Feature[]>('/overview/switches');
  if (!Array.isArray(features.data)) return null;
  return (
    <Paper variant="outlined" sx={{ p: 3 }}>
      <Typography variant="h6" component="h2">
        Features
      </Typography>
      <List sx={{ maxWidth: 420 }}>
        {features.data.map((item) => (
          <FeatureRow key={item.key} item={item} />
        ))}
      </List>
    </Paper>
  );
}
