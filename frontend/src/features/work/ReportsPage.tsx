import { Button, Stack } from '@mui/material';
import { useState } from 'react';
import { apiBlob } from '@/shared/api/apiClient';
import { today, useApi } from './data';
import { DataTable, type Column } from './DataTable';
import { Input } from './Input';
import { Loaded, Page } from './kit';

interface Report {
  columns: string[];
  rows: string[][];
}

interface Range {
  kind: string;
  from: string;
  to: string;
}

const kinds = [
  { value: 'time', label: 'Time logs' },
  { value: 'weekly', label: 'Weekly summary' },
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

function Filters(props: { range: Range; onChange: (range: Range) => void }): React.JSX.Element {
  const { range } = props;
  const set = (name: keyof Range) => (value: string) => {
    props.onChange({ ...range, [name]: value });
  };
  return (
    <Stack direction="row" spacing={2} useFlexGap sx={{ flexWrap: 'wrap' }}>
      <Input
        field={{ name: 'kind', label: 'Report', type: 'select', options: kinds }}
        value={range.kind}
        onChange={set('kind')}
      />
      <Input
        field={{ name: 'from', label: 'From', type: 'date' }}
        value={range.from}
        onChange={set('from')}
      />
      <Input
        field={{ name: 'to', label: 'To', type: 'date' }}
        value={range.to}
        onChange={set('to')}
      />
    </Stack>
  );
}

const columnsOf = (report: Report): Column<string[]>[] =>
  report.columns.map((title, index) => [title, (row) => row[index]]);

export function ReportsPage({ canExport }: { canExport: boolean }): React.JSX.Element {
  const [range, setRange] = useState<Range>(() => ({
    kind: 'time',
    from: `${today().slice(0, 8)}01`,
    to: today(),
  }));
  const kind = range.kind === '' ? 'time' : range.kind;
  const query = `from=${range.from}&to=${range.to}`;
  const isReady = range.from !== '' && range.to !== '';
  const report = useApi<Report>(`/reports/${kind}?${query}`, isReady);
  const save = (): void => {
    void download(`/reports/${kind}/csv?${query}`, `${kind}-report.csv`);
  };
  const exportCsv = (
    <Button variant="contained" onClick={save}>
      Export CSV
    </Button>
  );
  return (
    <Page title="Reports" actions={canExport && exportCsv}>
      <Filters range={range} onChange={setRange} />
      <Loaded query={report}>
        {(data) => <DataTable label="Report" rows={data.rows} columns={columnsOf(data)} />}
      </Loaded>
    </Page>
  );
}
