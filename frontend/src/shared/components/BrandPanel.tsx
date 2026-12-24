import { AssignmentTurnedInOutlined, InsightsOutlined, TimerOutlined } from '@mui/icons-material';
import { Box, Stack, Typography } from '@mui/material';
import { keyframes } from '@mui/material/styles';
import { BrandMark } from '@/shared/components/BrandMark';
import { Messages } from '@/shared/constants/messages';
import { brandGradient } from '@/shared/theme/theme';

const float = keyframes`
  from { transform: translate3d(0, 0, 0) scale(1); }
  to { transform: translate3d(24px, -32px, 0) scale(1.12); }
`;

const highlights = [
  { Icon: TimerOutlined, text: Messages.highlightLog },
  { Icon: AssignmentTurnedInOutlined, text: Messages.highlightApprove },
  { Icon: InsightsOutlined, text: Messages.highlightReport },
];

function Orb({ top, left }: { top: string; left: string }): React.JSX.Element {
  return (
    <Box
      aria-hidden
      sx={{
        position: 'absolute',
        top,
        left,
        width: 320,
        height: 320,
        borderRadius: '50%',
        background: 'radial-gradient(circle, rgb(255 255 255 / 22%), transparent 70%)',
        animation: `${float} 9s ease-in-out infinite alternate`,
      }}
    />
  );
}

function Highlights(): React.JSX.Element {
  return (
    <Stack component="ul" spacing={2} sx={{ listStyle: 'none', p: 0, m: 0 }}>
      {highlights.map(({ Icon, text }) => (
        <Stack component="li" direction="row" spacing={2} key={text} sx={{ alignItems: 'center' }}>
          <Box sx={{ display: 'flex', p: 1, borderRadius: 2, bgcolor: 'rgb(255 255 255 / 16%)' }}>
            <Icon />
          </Box>
          <Typography>{text}</Typography>
        </Stack>
      ))}
    </Stack>
  );
}

/** The left half of the signed-out screens, hidden on small displays. */
export function BrandPanel(): React.JSX.Element {
  return (
    <Box
      component="aside"
      sx={{
        display: { xs: 'none', md: 'flex' },
        flexDirection: 'column',
        justifyContent: 'center',
        gap: 4,
        p: 8,
        position: 'relative',
        overflow: 'hidden',
        color: 'common.white',
        background: brandGradient,
      }}
    >
      <Orb top="-8%" left="-10%" />
      <Orb top="62%" left="58%" />
      <BrandMark size={56} />
      <Typography variant="h3" component="p">
        {Messages.tagline}
      </Typography>
      <Highlights />
    </Box>
  );
}
