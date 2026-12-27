import { MoreVert } from '@mui/icons-material';
import { IconButton, Menu, MenuItem } from '@mui/material';
import { useState } from 'react';
import { Link } from 'react-router';

export interface RowChoice {
  label: string;
  tone?: 'success.main' | 'error.main';
  /** A page to open; otherwise onClick runs. */
  to?: string;
  onClick?: () => void;
}

function Choice({ choice, close }: { choice: RowChoice; close: () => void }): React.JSX.Element {
  const sx = choice.tone === undefined ? {} : { color: choice.tone };
  const choose = (): void => {
    close();
    choice.onClick?.();
  };
  if (choice.to !== undefined) {
    return (
      <MenuItem component={Link} to={choice.to} sx={sx} onClick={choose}>
        {choice.label}
      </MenuItem>
    );
  }
  return (
    <MenuItem sx={sx} onClick={choose}>
      {choice.label}
    </MenuItem>
  );
}

/** A table row's actions behind three dots. A row with nothing to do shows nothing. */
export function RowMenu(props: {
  name?: string;
  choices: RowChoice[];
  isBusy?: boolean;
}): React.JSX.Element | null {
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const close = (): void => {
    setAnchor(null);
  };
  if (props.choices.length === 0) return null;
  return (
    <>
      <IconButton
        aria-label={props.name === undefined ? 'Actions' : `Actions for ${props.name}`}
        size="small"
        disabled={props.isBusy === true}
        onClick={(event) => {
          setAnchor(event.currentTarget);
        }}
      >
        <MoreVert fontSize="small" />
      </IconButton>
      <Menu anchorEl={anchor} open={anchor !== null} onClose={close}>
        {props.choices.map((choice) => (
          <Choice key={choice.label} choice={choice} close={close} />
        ))}
      </Menu>
    </>
  );
}
