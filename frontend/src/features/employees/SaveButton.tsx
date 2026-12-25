import { Button } from '@mui/material';

export function SaveButton(props: {
  label: string;
  isPending: boolean;
  isDisabled?: boolean;
  onClick: () => void;
}): React.JSX.Element {
  return (
    <Button
      variant="contained"
      disabled={props.isDisabled}
      loading={props.isPending}
      onClick={props.onClick}
    >
      {props.label}
    </Button>
  );
}
