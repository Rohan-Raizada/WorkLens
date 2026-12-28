import { ActionMenu, type Action } from './ActionMenu';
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
import { EntityDialog, Loaded, Page, toBody } from './kit';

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
    {
      name: 'description',
      minLength: 3,
      maxLength: 2000,
      label: 'What is blocking you?',
      type: 'multiline',
      required: true,
    },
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

function Resolution({
  blocker,
  onClose,
}: {
  blocker: Blocker;
  onClose: () => void;
}): React.JSX.Element {
  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="sm">
      <DialogTitle>{`Resolution for ${blocker.taskKey}`}</DialogTitle>
      <DialogContent>
        <Typography sx={{ pt: 2 }}>{blocker.resolution}</Typography>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Close</Button>
      </DialogActions>
    </Dialog>
  );
}

const resolveFields = [
  {
    name: 'text',
    minLength: 3,
    maxLength: 2000,
    label: 'How was it resolved?',
    type: 'multiline',
    required: true,
  } as const,
];

function actionsFor(row: Blocker, canResolve: boolean): Action[] {
  if (row.status === 'OPEN') {
    if (!canResolve) return [];
    const path = `/blockers/${row.id}/resolve`;
    return [
      {
        label: 'Resolve',
        fields: resolveFields,
        ask: (values) => ({ path, method: 'POST', body: values }),
      },
    ];
  }
  if (row.resolution === null) return [];
  return [
    { label: 'View resolution', open: (close) => <Resolution blocker={row} onClose={close} /> },
  ];
}

const rowAction = (row: Blocker, canResolve: boolean): React.ReactNode => {
  const actions = actionsFor(row, canResolve);
  return actions.length > 0 && <ActionMenu name={row.taskKey} actions={actions} />;
};

interface Rights {
  canRaise: boolean;
  canResolve: boolean;
}

function RaiseButton(): React.JSX.Element {
  const [isRaising, setIsRaising] = useState(false);
  return (
    <>
      <Button
        variant="contained"
        onClick={() => {
          setIsRaising(true);
        }}
      >
        Raise blocker
      </Button>
      {isRaising && (
        <RaiseDialog
          onClose={() => {
            setIsRaising(false);
          }}
        />
      )}
    </>
  );
}

export function BlockersPage({ canRaise, canResolve }: Rights): React.JSX.Element {
  const blockers = useApi<Blocker[]>('/blockers');
  return (
    <Page title="Blockers" actions={canRaise && <RaiseButton />}>
      <Loaded query={blockers}>
        {(rows) => (
          <DataTable
            label="Blockers"
            rows={rows}
            columns={columns}
            actions={(row) => rowAction(row, canResolve)}
          />
        )}
      </Loaded>
    </Page>
  );
}
