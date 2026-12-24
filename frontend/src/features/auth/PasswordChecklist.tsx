import { CheckCircle, RadioButtonUnchecked } from '@mui/icons-material';
import { Box, LinearProgress, Stack, Typography } from '@mui/material';
import {
  checkPassword,
  type PasswordOwner,
  type PasswordRule,
} from '@/features/auth/passwordRules';
import { Messages } from '@/shared/constants/messages';

function strengthColour(share: number): 'error' | 'warning' | 'success' {
  if (share === 100) return 'success';
  return share >= 50 ? 'warning' : 'error';
}

function RuleRow({ rule }: { rule: PasswordRule }): React.JSX.Element {
  const state = rule.isMet ? Messages.ruleMet : Messages.ruleNotMet;
  const Icon = rule.isMet ? CheckCircle : RadioButtonUnchecked;
  return (
    <Stack
      component="li"
      direction="row"
      spacing={1}
      aria-label={`${state}: ${rule.label}`}
      sx={{ alignItems: 'center' }}
    >
      <Icon fontSize="small" color={rule.isMet ? 'success' : 'disabled'} />
      <Typography variant="body2" color={rule.isMet ? 'text.primary' : 'text.secondary'}>
        {rule.label}
      </Typography>
    </Stack>
  );
}

const barStyle = { height: 6, borderRadius: 3, mb: 1.5 } as const;

const listStyle = {
  listStyle: 'none',
  p: 0,
  m: 0,
  display: 'grid',
  gap: 0.75,
  gridTemplateColumns: { sm: '1fr 1fr' },
} as const;

export function PasswordChecklist(props: {
  password: string;
  owner: PasswordOwner;
}): React.JSX.Element {
  const rules = checkPassword(props.password, props.owner);
  const share = (rules.filter((rule) => rule.isMet).length / rules.length) * 100;
  return (
    <Box sx={{ my: 1 }}>
      <LinearProgress
        variant="determinate"
        value={share}
        color={strengthColour(share)}
        aria-label={Messages.passwordStrength}
        sx={barStyle}
      />
      <Box component="ul" sx={listStyle}>
        {rules.map((rule) => (
          <RuleRow key={rule.code} rule={rule} />
        ))}
      </Box>
    </Box>
  );
}
