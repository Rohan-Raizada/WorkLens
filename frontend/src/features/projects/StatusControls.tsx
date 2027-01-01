import { ExpandMore } from '@mui/icons-material';
import { Button, Menu, MenuItem } from '@mui/material';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import {
  unarchiveProject,
  type Project,
  type ProjectStatus,
} from '@/features/projects/projectsApi';
import { StatusDialog } from '@/features/projects/StatusDialog';
import { moveLabel } from '@/features/projects/statusMoves';
import { ProjectMessages } from '@/shared/constants/projectMessages';

function MoveItems(props: {
  project: Project;
  anchor: HTMLElement | null;
  onClose: () => void;
  onChoose: (status: ProjectStatus) => void;
}): React.JSX.Element {
  return (
    <Menu open={props.anchor !== null} anchorEl={props.anchor} onClose={props.onClose}>
      {props.project.allowedStatuses.map((status) => (
        <MenuItem
          key={status}
          onClick={() => {
            props.onClose();
            props.onChoose(status);
          }}
        >
          {moveLabel(props.project, status)}
        </MenuItem>
      ))}
    </Menu>
  );
}

function StatusMenu(props: {
  project: Project;
  onChoose: (status: ProjectStatus) => void;
}): React.JSX.Element {
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  return (
    <>
      <Button
        variant="outlined"
        endIcon={<ExpandMore />}
        onClick={(event) => {
          setAnchor(event.currentTarget);
        }}
      >
        {ProjectMessages.changeStatus}
      </Button>
      <MoveItems
        project={props.project}
        anchor={anchor}
        onClose={() => {
          setAnchor(null);
        }}
        onChoose={props.onChoose}
      />
    </>
  );
}

function Unarchive({ project }: { project: Project }): React.JSX.Element {
  const queries = useQueryClient();
  const run = useMutation({
    meta: { showError: true },
    mutationFn: async () => {
      await unarchiveProject(project);
      await queries.invalidateQueries();
    },
  });
  return (
    <Button
      variant="outlined"
      loading={run.isPending}
      color={run.isError ? 'error' : 'primary'}
      onClick={() => {
        run.mutate();
      }}
    >
      {ProjectMessages.unarchive}
    </Button>
  );
}

export function StatusControls({ project }: { project: Project }): React.JSX.Element | null {
  const [target, setTarget] = useState<ProjectStatus | null>(null);
  if (project.canUnarchive) return <Unarchive project={project} />;
  if (project.allowedStatuses.length === 0) return null;
  return (
    <>
      <StatusMenu project={project} onChoose={setTarget} />
      {target !== null && (
        <StatusDialog
          project={project}
          to={target}
          onClose={() => {
            setTarget(null);
          }}
        />
      )}
    </>
  );
}
