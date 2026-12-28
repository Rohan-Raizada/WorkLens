import { Alert, Snackbar } from '@mui/material';
import { useEffect, useState } from 'react';
import { onNotice, type Notice } from '@/shared/notify';

const SHOWN_FOR_MS = 4000;

function useNotices(): { notice: Notice | null; isOpen: boolean; close: () => void } {
  const [notice, setNotice] = useState<Notice | null>(null);
  const [isOpen, setIsOpen] = useState(false);
  useEffect(
    () =>
      onNotice((next) => {
        setNotice(next);
        setIsOpen(true);
      }),
    [],
  );
  const close = (): void => {
    setIsOpen(false);
  };
  return { notice, isOpen, close };
}

export function Toaster(): React.JSX.Element {
  const { notice, isOpen, close } = useNotices();
  return (
    <Snackbar
      open={isOpen}
      autoHideDuration={SHOWN_FOR_MS}
      onClose={close}
      anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}
    >
      <Alert
        role={notice?.severity === 'error' ? 'alert' : 'status'}
        severity={notice?.severity ?? 'success'}
        variant="filled"
        onClose={close}
      >
        {notice?.text}
      </Alert>
    </Snackbar>
  );
}
