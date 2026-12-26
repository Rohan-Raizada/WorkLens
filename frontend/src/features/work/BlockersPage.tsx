import { Button, Chip } from '@mui/material';
import { useState } from 'react';
import { AskButton, DataTable, EntityDialog, Loaded, Page, toBody, useApi, useLookup } from './kit';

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
}

function RaiseDialog({ onClose }: { onClose: () => void }): React.JSX.Element {
  const tasks = useLookup('tasks');
  const types = useLookup('blockerTypes');
  const people = useLookup('people');
  return (
    <EntityDialog
      title="Raise a blocker"
      fields={[
        { name: 'taskId', label: 'Task', type: 'select', options: tasks, required: true },
        { name: 'blockerTypeId', label: 'Type', type: 'select', options: types, required: true },
        { name: 'description', label: 'What is blocking you?', type: 'multiline', required: true },
        { name: 'ownerId', label: 'Who should resolve it?', type: 'select', options: people },
      ]}
      call={(values) => ({ path: '/blockers', method: 'POST', body: toBody(values) })}
      onClose={onClose}
    />
  );
}

export function BlockersPage(): React.JSX.Element {
  const [isRaising, setIsRaising] = useState(false);
  const blockers = useApi<Blocker[]>('/blockers');
  return (
    <Page
      title="Blockers"
      actions={
        <Button variant="contained" onClick={() => setIsRaising(true)}>
          Raise blocker
        </Button>
      }
    >
      <Loaded query={blockers}>
        {(rows) => (
          <DataTable
            label="Blockers"
            rows={rows}
            columns={[
              ['Task', (row) => row.taskKey],
              ['Type', (row) => row.typeName],
              ['Description', (row) => row.description],
              ['Raised by', (row) => row.raisedBy],
              ['Owner', (row) => row.ownerName ?? '—'],
              [
                'Status',
                (row) => (
                  <Chip
                    size="small"
                    color={row.status === 'OPEN' ? 'warning' : 'success'}
                    label={row.status}
                  />
                ),
              ],
              ['Resolution', (row) => row.resolution],
            ]}
            actions={(row) =>
              row.status === 'OPEN' && (
                <AskButton
                  label="Resolve"
                  fields={[
                    {
                      name: 'text',
                      label: 'How was it resolved?',
                      type: 'multiline',
                      required: true,
                    },
                  ]}
                  call={(values) => ({
                    path: `/blockers/${row.id}/resolve`,
                    method: 'POST',
                    body: values,
                  })}
                />
              )
            }
          />
        )}
      </Loaded>
      {isRaising && <RaiseDialog onClose={() => setIsRaising(false)} />}
    </Page>
  );
}
