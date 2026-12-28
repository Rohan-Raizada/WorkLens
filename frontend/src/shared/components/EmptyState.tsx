import { InboxOutlined } from '@mui/icons-material';
import { Paper, Stack, Typography } from '@mui/material';

const boxStyle = { alignItems: 'center', py: 3, px: 2, color: 'text.secondary' } as const;

/** Says a list is empty, in the same card a filled list uses, so it never looks like a fault. */
export function EmptyState({ text }: { text: string }): React.JSX.Element {
  return (
    <Paper variant="outlined">
      <Stack spacing={1} sx={boxStyle}>
        <InboxOutlined color="disabled" />
        <Typography variant="body2">{text}</Typography>
      </Stack>
    </Paper>
  );
}
