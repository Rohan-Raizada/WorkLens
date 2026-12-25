import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  TextField,
} from '@mui/material';
import { useMutation, useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { useState } from 'react';
import { changeStatus, type Project, type ProjectStatus } from '@/features/projects/projectsApi';
import { isReopening, moveLabel } from '@/features/projects/statusMoves';
import { errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor, Messages } from '@/shared/constants/messages';
import { ProjectMessages } from '@/shared/constants/projectMessages';

interface StatusProps {
  project: Project;
  to: ProjectStatus;
  onClose: () => void;
}

type Move = UseMutationResult<void, Error, void>;

function ReasonField(props: {
  required: boolean;
  value: string;
  onChange: (value: string) => void;
}): React.JSX.Element {
  return (
    <TextField
      fullWidth
      multiline
      sx={{ mt: 1 }}
      label={ProjectMessages.reason}
      required={props.required}
      slotProps={{ htmlInput: { maxLength: 500 } }}
      value={props.value}
      onChange={(event) => {
        props.onChange(event.target.value);
      }}
    />
  );
}

function useMove({ project, to, onClose }: StatusProps, reason: string): Move {
  const queries = useQueryClient();
  return useMutation({
    mutationFn: async () => {
      await changeStatus(project, to, reason);
      await queries.invalidateQueries();
      onClose();
    },
  });
}

export function StatusDialog(props: StatusProps): React.JSX.Element {
  const { project, to, onClose } = props;
  const [reason, setReason] = useState('');
  const move = useMove(props, reason);
  const required = isReopening(project, to);
  const label = moveLabel(project, to);
  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="xs">
      <DialogTitle>{`${label}: ${project.name}`}</DialogTitle>
      <DialogContent>
        {move.isError && <Alert severity="error">{errorMessageFor(errorCodeOf(move.error))}</Alert>}
        <ReasonField required={required} value={reason} onChange={setReason} />
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>{Messages.cancel}</Button>
        <Button
          variant="contained"
          disabled={required && reason.trim() === ''}
          loading={move.isPending}
          onClick={() => {
            move.mutate();
          }}
        >
          {label}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
