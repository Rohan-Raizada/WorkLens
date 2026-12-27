import { Box, Card, Stack, Typography } from '@mui/material';
import { useId } from 'react';

const cardStyle = { p: 2.5, borderRadius: 3, height: '100%' } as const;

/** A titled panel of a page, with room for one action beside the title. */
export function SectionCard(props: {
  title: string;
  action?: React.ReactNode;
  children: React.ReactNode;
}): React.JSX.Element {
  const id = useId();
  return (
    <Card component="section" variant="outlined" aria-labelledby={id} sx={cardStyle}>
      <Stack direction="row" spacing={1} sx={{ alignItems: 'center', mb: 2 }}>
        <Typography id={id} variant="h6" component="h2" sx={{ flexGrow: 1 }}>
          {props.title}
        </Typography>
        <Box>{props.action}</Box>
      </Stack>
      {props.children}
    </Card>
  );
}
