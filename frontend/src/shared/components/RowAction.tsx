import { IconButton, Tooltip } from '@mui/material';

/** An icon button in a table row, named for screen readers and on hover. */
export function RowAction(props: {
  label: string;
  icon: React.JSX.Element;
  disabled?: boolean;
  onClick: () => void;
}): React.JSX.Element {
  return (
    <Tooltip title={props.label}>
      <span>
        <IconButton aria-label={props.label} disabled={props.disabled} onClick={props.onClick}>
          {props.icon}
        </IconButton>
      </span>
    </Tooltip>
  );
}
