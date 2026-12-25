import { ContentCopy } from '@mui/icons-material';
import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Typography,
} from '@mui/material';
import { useState } from 'react';
import type { Credential } from '@/features/employees/employeesApi';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';

function Secret({ credential }: { credential: Credential }): React.JSX.Element {
  return (
    <>
      <Typography>{EmployeeMessages.login(credential.email)}</Typography>
      <Typography>{EmployeeMessages.temporaryPassword}</Typography>
      <Typography component="code" variant="h6" sx={{ fontFamily: 'monospace' }}>
        {credential.temporaryPassword}
      </Typography>
      <Alert severity="warning" sx={{ mt: 2 }}>
        {EmployeeMessages.shownOnce}
      </Alert>
    </>
  );
}

/** Only Done closes it: the password cannot be shown a second time. */
export function CredentialDialog(props: {
  credential: Credential;
  onDone: () => void;
}): React.JSX.Element {
  const [isCopied, setIsCopied] = useState(false);
  const copy = (): void => {
    void navigator.clipboard.writeText(props.credential.temporaryPassword).then(() => {
      setIsCopied(true);
    });
  };
  return (
    <Dialog open>
      <DialogTitle>{EmployeeMessages.credentialTitle}</DialogTitle>
      <DialogContent>
        <Secret credential={props.credential} />
      </DialogContent>
      <DialogActions>
        <Button startIcon={<ContentCopy />} onClick={copy}>
          {isCopied ? EmployeeMessages.copied : EmployeeMessages.copy}
        </Button>
        <Button variant="contained" onClick={props.onDone}>
          {EmployeeMessages.done}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
