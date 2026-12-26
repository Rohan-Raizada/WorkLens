import { Button, Stack } from '@mui/material';
import { useState } from 'react';
import { apiBlob } from '@/shared/api/apiClient';
import { DataTable, Input, Loaded, Page, today, useApi } from './kit';

interface Report {
  columns: string[];
  rows: string[][];
}

const kinds = [
  { value: 'time', label: 'Time logs' },
  { value: 'projects', label: 'Hours by project' },
  { value: 'utilisation', label: 'Utilisation' },
  { value: 'tasks', label: 'Tasks' },
  { value: 'blockers', label: 'Blockers' },
  { value: 'leave', label: 'Leave' },
];

async function download(path: string, name: string): Promise<void> {
  const url = URL.createObjectURL(await apiBlob(path));
  const link = document.createElement('a');
  link.href = url;
  link.download = name;
  link.click();
  URL.revokeObjectURL(url);
}

export function ReportsPage({ canExport }: { canExport: boolean }): React.JSX.Element {
  const [kind, setKind] = useState('time');
  const [from, setFrom] = useState(`${today().slice(0, 8)}01`);
  const [to, setTo] = useState(today());
  const range = `from=${from}&to=${to}`;
  const report = useApi<Report>(`/reports/${kind || 'time'}?${range}`, from !== '' && to !== '');
  const exportCsv = (
    <Button
      variant="contained"
      onClick={() => void download(`/reports/${kind}/csv?${range}`, `${kind}-report.csv`)}
    >
      Export CSV
    </Button>
  );
  return (
    <Page title="Reports" actions={canExport && exportCsv}>
      <Stack direction="row" spacing={2} useFlexGap sx={{ flexWrap: 'wrap' }}>
        <Input
          field={{ name: 'kind', label: 'Report', type: 'select', options: kinds }}
          value={kind}
          onChange={setKind}
        />
        <Input
          field={{ name: 'from', label: 'From', type: 'date' }}
          value={from}
          onChange={setFrom}
        />
        <Input field={{ name: 'to', label: 'To', type: 'date' }} value={to} onChange={setTo} />
      </Stack>
      <Loaded query={report}>
        {(data) => (
          <DataTable
            label="Report"
            rows={data.rows}
            columns={data.columns.map(
              (title, index): [string, (row: string[]) => React.ReactNode] => [
                title,
                (row) => row[index],
              ],
            )}
          />
        )}
      </Loaded>
    </Page>
  );
}
