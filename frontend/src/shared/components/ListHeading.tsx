import { Add } from '@mui/icons-material';
import { Button, Stack, Typography } from '@mui/material';

/** A page title with its button for adding an item. */
export function ListHeading(props: {
  title: string;
  newLabel: string;
  onNew: () => void;
}): React.JSX.Element {
  return (
    <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
      <Typography variant="h4" component="h1" sx={{ flexGrow: 1 }}>
        {props.title}
      </Typography>
      <Button variant="contained" startIcon={<Add />} onClick={props.onNew}>
        {props.newLabel}
      </Button>
    </Stack>
  );
}
