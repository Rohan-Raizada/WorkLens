import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle } from '@mui/material';
import { errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor, Messages } from '@/shared/constants/messages';

interface ConfirmProps {
  title: string;
  detail: string;
  confirmLabel: string;
  isPending: boolean;
  error: Error | null;
  onConfirm: () => void;
  onClose: () => void;
}

export function ConfirmActionDialog(props: ConfirmProps): React.JSX.Element {
  return (
    <Dialog open onClose={props.onClose}>
      <DialogTitle>{props.title}</DialogTitle>
      <DialogContent>
        {props.error === null ? (
          props.detail
        ) : (
          <Alert severity="error">{errorMessageFor(errorCodeOf(props.error))}</Alert>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={props.onClose}>{Messages.cancel}</Button>
        <Button variant="contained" loading={props.isPending} onClick={props.onConfirm}>
          {props.confirmLabel}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
