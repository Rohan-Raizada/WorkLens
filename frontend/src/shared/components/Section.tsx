import { Stack, Typography } from '@mui/material';

/** A titled part of a page: heading, one action on the right, then a card or table. */
export function Section(props: {
  title: string;
  action?: React.ReactNode;
  children: React.ReactNode;
}): React.JSX.Element {
  return (
    <Stack spacing={1.5}>
      <Stack direction="row" spacing={2} sx={{ alignItems: 'center', minHeight: 36 }}>
        <Typography variant="h6" component="h2" sx={{ flexGrow: 1 }}>
          {props.title}
        </Typography>
        {props.action}
      </Stack>
      {props.children}
    </Stack>
  );
}
