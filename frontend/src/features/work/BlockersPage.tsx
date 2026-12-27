import {
  Button,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Typography,
} from '@mui/material';
import { useState } from 'react';
import { useApi, useLookup, type Option } from './data';
import { DataTable, type Column } from './DataTable';
import type { Field } from './Input';
import { AskButton, EntityDialog, Loaded, Page, toBody } from './kit';

interface Blocker {
  id: string;
  taskKey: string;
  typeName: string;
  description: string;
  raisedBy: string;
  ownerName: string | null;
  status: string;
  resolution: string | null;
  raisedUtc: string;
  severity: string;
  ageDays: number;
  escalated: boolean;
}

function fieldsFor(tasks: Option[], types: Option[], people: Option[]): Field[] {
  return [
    { name: 'taskId', label: 'Task', type: 'select', options: tasks, required: true },
    { name: 'blockerTypeId', label: 'Type', type: 'select', options: types, required: true },
    { name: 'description', label: 'What is blocking you?', type: 'multiline', required: true },
    {
      name: 'severity',
      label: 'Severity',
      type: 'select',
      options: ['LOW', 'MEDIUM', 'HIGH', 'CRITICAL'].map((value) => ({ value, label: value })),
    },
    { name: 'ownerId', label: 'Who should resolve it?', type: 'select', options: people },
  ];
}

function RaiseDialog({ onClose }: { onClose: () => void }): React.JSX.Element {
  const tasks = useLookup('tasks');
  const types = useLookup('blockerTypes');
  const people = useLookup('people');
  return (
    <EntityDialog
      title="Raise a blocker"
      fields={fieldsFor(tasks, types, people)}
      call={(values) => ({ path: '/blockers', method: 'POST', body: toBody(values) })}
      onClose={onClose}
    />
  );
}

const columns: Column<Blocker>[] = [
  ['Task', (row) => row.taskKey],
  ['Severity', (row) => row.severity],
  ['Age', (row) => `${String(row.ageDays)} d${row.escalated ? ' · escalated' : ''}`],
  ['Type', (row) => row.typeName],
  ['Description', (row) => row.description],
  ['Raised by', (row) => row.raisedBy],
  ['Owner', (row) => row.ownerName ?? '—'],
  [
    'Status',
    (row) => (
      <Chip size="small" color={row.status === 'OPEN' ? 'warning' : 'success'} label={row.status} />
    ),
  ],
];

function ViewResolution({ blocker }: { blocker: Blocker }): React.JSX.Element {
  const [isOpen, setIsOpen] = useState(false);
  const close = (): void => {
    setIsOpen(false);
  };
  return (
    <>
      <Button
        size="small"
        onClick={() => {
          setIsOpen(true);
        }}
      >
        View resolution
      </Button>
      <Dialog open={isOpen} onClose={close} fullWidth maxWidth="sm">
        <DialogTitle>{`Resolution for ${blocker.taskKey}`}</DialogTitle>
        <DialogContent>
          <Typography sx={{ pt: 2 }}>{blocker.resolution}</Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={close}>Close</Button>
        </DialogActions>
      </Dialog>
    </>
  );
}

const rowAction = (row: Blocker): React.ReactNode =>
  row.status === 'OPEN' ? (
    <AskButton
      label="Resolve"
      fields={[{ name: 'text', label: 'How was it resolved?', type: 'multiline', required: true }]}
      call={(values) => ({ path: `/blockers/${row.id}/resolve`, method: 'POST', body: values })}
    />
  ) : (
    row.resolution !== null && <ViewResolution blocker={row} />
  );

export function BlockersPage(): React.JSX.Element {
  const [isRaising, setIsRaising] = useState(false);
  const blockers = useApi<Blocker[]>('/blockers');
  const add = (
    <Button
      variant="contained"
      onClick={() => {
        setIsRaising(true);
      }}
    >
      Raise blocker
    </Button>
  );
  return (
    <Page title="Blockers" actions={add}>
      <Loaded query={blockers}>
        {(rows) => <DataTable label="Blockers" rows={rows} columns={columns} actions={rowAction} />}
      </Loaded>
      {isRaising && (
        <RaiseDialog
          onClose={() => {
            setIsRaising(false);
          }}
        />
      )}
    </Page>
  );
}
