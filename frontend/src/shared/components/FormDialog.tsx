import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle } from '@mui/material';
import { errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor, Messages } from '@/shared/constants/messages';

interface FormDialogProps {
  title: string;
  saveLabel: string;
  canSave: boolean;
  isSaving: boolean;
  error: Error | null;
  onSave: () => void;
  onClose: () => void;
  children: React.ReactNode;
}

function Actions(props: FormDialogProps): React.JSX.Element {
  return (
    <DialogActions>
      <Button onClick={props.onClose}>{Messages.cancel}</Button>
      <Button
        variant="contained"
        disabled={!props.canSave}
        loading={props.isSaving}
        onClick={props.onSave}
      >
        {props.saveLabel}
      </Button>
    </DialogActions>
  );
}

/** A dialog with a form, a save button and the save error. */
export function FormDialog(props: FormDialogProps): React.JSX.Element {
  return (
    <Dialog open onClose={props.onClose} fullWidth maxWidth="sm">
      <DialogTitle>{props.title}</DialogTitle>
      <DialogContent>
        {props.error !== null && (
          <Alert severity="error" sx={{ mb: 2 }}>
            {errorMessageFor(errorCodeOf(props.error))}
          </Alert>
        )}
        {props.children}
      </DialogContent>
      <Actions {...props} />
    </Dialog>
  );
}
