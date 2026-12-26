import { Box, Card, CardActionArea, CardContent, Typography } from '@mui/material';
import { Link } from 'react-router';
import { useApi } from './data';

interface DashboardCard {
  label: string;
  value: string;
  link: string;
}

function Tile({ card }: { card: DashboardCard }): React.JSX.Element {
  return (
    <Card variant="outlined">
      <CardActionArea component={Link} to={card.link}>
        <CardContent>
          <Typography color="text.secondary">{card.label}</Typography>
          <Typography variant="h5">{card.value}</Typography>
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
      sx={{ display: 'grid', gap: 2, gridTemplateColumns: 'repeat(auto-fill, minmax(200px, 1fr))' }}
    >
      {all.map((card) => (
        <Tile key={card.label} card={card} />
      ))}
    </Box>
  );
}
