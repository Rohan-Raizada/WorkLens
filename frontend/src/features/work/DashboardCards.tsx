import { ArrowForward } from '@mui/icons-material';
import { Box, Card, CardActionArea, CardContent, Stack, Typography } from '@mui/material';
import { Link } from 'react-router';
import { softShadow } from '@/shared/theme/theme';
import { useApi } from './data';

interface DashboardCard {
  label: string;
  value: string;
  link: string;
}

const tileStyle = {
  borderRadius: 3,
  borderTop: 3,
  borderTopColor: 'primary.main',
  transition: 'transform .2s, box-shadow .2s',
  '&:hover, &:focus-within': { transform: 'translateY(-3px)', boxShadow: softShadow },
} as const;

function Tile({ card }: { card: DashboardCard }): React.JSX.Element {
  return (
    <Card variant="outlined" sx={tileStyle}>
      <CardActionArea component={Link} to={card.link}>
        <CardContent>
          <Stack direction="row" sx={{ alignItems: 'center', justifyContent: 'space-between' }}>
            <Typography variant="body2" color="text.secondary">
              {card.label}
            </Typography>
            <ArrowForward fontSize="small" color="action" />
          </Stack>
          <Typography variant="h4" component="p" sx={{ mt: 1 }}>
            {card.value}
          </Typography>
        </CardContent>
      </CardActionArea>
    </Card>
  );
}

export function DashboardCards(): React.JSX.Element {
  const cards = useApi<DashboardCard[]>('/overview/dashboard');
  const all = Array.isArray(cards.data) ? cards.data : [];
  return (
    <Box
      sx={{ display: 'grid', gap: 2, gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))' }}
    >
      {all.map((card) => (
        <Tile key={card.label} card={card} />
      ))}
    </Box>
  );
}
