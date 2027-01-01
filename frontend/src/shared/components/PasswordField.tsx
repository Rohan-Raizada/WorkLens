import { Visibility, VisibilityOff } from '@mui/icons-material';
import { IconButton, InputAdornment, TextField } from '@mui/material';
import { useState } from 'react';
import type { UseFormRegisterReturn } from 'react-hook-form';
import { useCapsLock } from '@/shared/components/useCapsLock';
import { Messages } from '@/shared/constants/messages';

// Edge adds its own reveal and clear buttons, which would sit beside ours.
const hideBrowserButtons = {
  '& input::-ms-reveal, & input::-ms-clear': { display: 'none' },
} as const;

interface PasswordFieldProps {
  label: string;
  autoComplete: 'current-password' | 'new-password';
  registration: UseFormRegisterReturn;
  error?: string | undefined;
}

function VisibilityToggle(props: { isShown: boolean; onToggle: () => void }): React.JSX.Element {
  const label = props.isShown ? Messages.hidePassword : Messages.showPassword;
  return (
    <InputAdornment position="end">
      <IconButton aria-label={label} onClick={props.onToggle} edge="end">
        {props.isShown ? <VisibilityOff /> : <Visibility />}
      </IconButton>
    </InputAdornment>
  );
}

export function PasswordField(props: PasswordFieldProps): React.JSX.Element {
  const [isShown, setIsShown] = useState(false);
  const capsLock = useCapsLock();
  const { ref, ...field } = props.registration;
  const toggle = (): void => {
    setIsShown(!isShown);
  };

  return (
    <TextField
      {...field}
      inputRef={ref}
      label={props.label}
      type={isShown ? 'text' : 'password'}
      autoComplete={props.autoComplete}
      error={props.error !== undefined}
      helperText={props.error ?? (capsLock.isOn ? Messages.capsLockOn : undefined)}
      onKeyUp={capsLock.watch}
      slotProps={{
        input: { endAdornment: <VisibilityToggle isShown={isShown} onToggle={toggle} /> },
      }}
      fullWidth
      margin="normal"
      sx={hideBrowserButtons}
    />
  );
}
