import { Box, Stack, Typography } from '@mui/material';

const iconStyle = {
  display: 'flex',
  p: 1,
  borderRadius: 2,
  bgcolor: 'action.selected',
  color: 'primary.main',
} as const;

const sectionStyle = {
  display: 'grid',
  gap: 3,
  p: 3,
  gridTemplateColumns: { md: '220px 1fr' },
} as const;

/** One titled group of a long form: what it is on the left, its fields on the right. */
export function FormSection(props: {
  icon: React.ReactNode;
  title: string;
  detail: string;
  children: React.ReactNode;
}): React.JSX.Element {
  return (
    <Box component="section" sx={sectionStyle}>
      <Stack spacing={1} sx={{ alignItems: 'flex-start' }}>
        <Box sx={iconStyle}>{props.icon}</Box>
        <Typography variant="subtitle1" component="h2" sx={{ fontWeight: 700 }}>
          {props.title}
        </Typography>
        <Typography variant="body2" color="text.secondary">
          {props.detail}
        </Typography>
      </Stack>
      <Box sx={{ minWidth: 0 }}>{props.children}</Box>
    </Box>
  );
}
