import { InboxOutlined } from '@mui/icons-material';
import { Stack, Typography } from '@mui/material';

const boxStyle = {
  alignItems: 'center',
  py: 4,
  px: 2,
  border: 1,
  borderStyle: 'dashed',
  borderColor: 'divider',
  borderRadius: 3,
  color: 'text.secondary',
  textAlign: 'center',
} as const;

/** Says a list is empty, so a blank space never looks like a fault. */
export function EmptyState({ text }: { text: string }): React.JSX.Element {
  return (
    <Stack spacing={1} sx={boxStyle}>
      <InboxOutlined fontSize="large" color="disabled" />
      <Typography variant="body2">{text}</Typography>
    </Stack>
  );
}
