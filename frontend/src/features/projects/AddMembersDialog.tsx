import {
  Button,
  Checkbox,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  FormControlLabel,
  FormGroup,
} from '@mui/material';
import { useMutation, useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { useState } from 'react';
import { addMembers, type Person } from '@/features/projects/projectsApi';
import { errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor, Messages } from '@/shared/constants/messages';
import { ProjectMessages } from '@/shared/constants/projectMessages';

interface AddProps {
  projectId: string;
  candidates: Person[];
  onClose: () => void;
}

interface AddState {
  chosen: string[];
  toggle: (id: string) => void;
  add: UseMutationResult<void, Error, void>;
}

function Candidates(props: {
  people: Person[];
  chosen: string[];
  toggle: (id: string) => void;
}): React.JSX.Element {
  if (props.people.length === 0) return <>{ProjectMessages.noCandidates}</>;
  return (
    <FormGroup>
      {props.people.map((person) => (
        <FormControlLabel
          key={person.id}
          label={person.name}
          control={
            <Checkbox
              checked={props.chosen.includes(person.id)}
              onChange={() => {
                props.toggle(person.id);
              }}
            />
          }
        />
      ))}
    </FormGroup>
  );
}

function useAddMembers({ projectId, onClose }: AddProps): AddState {
  const [chosen, setChosen] = useState<string[]>([]);
  const queries = useQueryClient();
  const add = useMutation({
    mutationFn: async () => {
      await addMembers(projectId, chosen);
      await queries.invalidateQueries();
      onClose();
    },
  });
  const toggle = (id: string): void => {
    setChosen((ids) => (ids.includes(id) ? ids.filter((other) => other !== id) : [...ids, id]));
  };
  return { chosen, toggle, add };
}

export function AddMembersDialog(props: AddProps): React.JSX.Element {
  const { candidates, onClose } = props;
  const { chosen, toggle, add } = useAddMembers(props);
  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="xs">
      <DialogTitle>{ProjectMessages.addMembers}</DialogTitle>
      <DialogContent>
        {add.isError && errorMessageFor(errorCodeOf(add.error))}
        <Candidates people={candidates} chosen={chosen} toggle={toggle} />
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>{Messages.cancel}</Button>
        <Button
          variant="contained"
          disabled={chosen.length === 0}
          loading={add.isPending}
          onClick={() => {
            add.mutate();
          }}
        >
          {ProjectMessages.add}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
