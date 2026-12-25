import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle } from '@mui/material';
import { useMutation, useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { useState } from 'react';
import { initialProject, isValidProject, type FieldsProps } from '@/features/projects/projectForm';
import { ProjectFields } from '@/features/projects/ProjectFields';
import { saveProject, type Project } from '@/features/projects/projectsApi';
import { errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor, Messages } from '@/shared/constants/messages';
import { ProjectMessages } from '@/shared/constants/projectMessages';

interface DialogProps {
  project: Project | null;
  canChooseOwner: boolean;
  onClose: () => void;
}

type ProjectForm = FieldsProps & { save: UseMutationResult<void, Error, void> };

function useProjectForm({ project, onClose }: DialogProps): ProjectForm {
  const [values, setValues] = useState(() => initialProject(project));
  const queries = useQueryClient();
  const save = useMutation({
    mutationFn: async () => {
      await saveProject(project, values);
      await queries.invalidateQueries();
      onClose();
    },
  });
  const change: FieldsProps['change'] = (patch) => {
    setValues((current) => ({ ...current, ...patch }));
  };
  return { values, change, save };
}

function Actions(props: {
  isValid: boolean;
  save: ProjectForm['save'];
  onClose: () => void;
}): React.JSX.Element {
  return (
    <DialogActions>
      <Button onClick={props.onClose}>{Messages.cancel}</Button>
      <Button
        variant="contained"
        disabled={!props.isValid}
        loading={props.save.isPending}
        onClick={() => {
          props.save.mutate();
        }}
      >
        {ProjectMessages.save}
      </Button>
    </DialogActions>
  );
}

export function ProjectDialog(props: DialogProps): React.JSX.Element {
  const { project, canChooseOwner, onClose } = props;
  const { values, change, save } = useProjectForm(props);
  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="sm">
      <DialogTitle>{project === null ? ProjectMessages.newProject : project.name}</DialogTitle>
      <DialogContent>
        {save.isError && <Alert severity="error">{errorMessageFor(errorCodeOf(save.error))}</Alert>}
        <ProjectFields
          values={values}
          change={change}
          isExisting={project !== null}
          canChooseOwner={canChooseOwner}
        />
      </DialogContent>
      <Actions isValid={isValidProject(values)} save={save} onClose={onClose} />
    </Dialog>
  );
}
