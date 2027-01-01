import { Button, Stack } from '@mui/material';
import { useState } from 'react';
import { Link } from 'react-router';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { apiBlob } from '@/shared/api/apiClient';
import { today, useApi } from './data';
import { DataTable, type Column } from './DataTable';
import { Input } from './Input';
import { Loaded, Page } from './kit';
import { PdfButton } from './PdfButton';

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

const participation = { value: 'participation', label: 'Event participation' };

function Dates(props: {
  range: Range;
  onChange: (name: keyof Range) => (value: string) => void;
}): React.JSX.Element {
  return (
    <>
      <Input
        field={{ name: 'from', label: 'From', type: 'date' }}
        value={props.range.from}
        onChange={props.onChange('from')}
      />
      <Input
        field={{ name: 'to', label: 'To', type: 'date' }}
        value={props.range.to}
        onChange={props.onChange('to')}
      />
    </>
  );
}

function Filters(props: {
  range: Range;
  canSeeAll: boolean;
  onChange: (range: Range) => void;
}): React.JSX.Element {
  const { range } = props;
  const set = (name: keyof Range) => (value: string) => {
    props.onChange({ ...range, [name]: value });
  };
  return (
    <Stack className="no-print" direction="row" spacing={2} useFlexGap sx={{ flexWrap: 'wrap' }}>
      <Input
        field={{
          name: 'kind',
          label: 'Report',
          type: 'select',
          options: props.canSeeAll ? [...kinds, participation] : kinds,
        }}
        value={range.kind}
        onChange={set('kind')}
      />
      <Dates range={range} onChange={set} />
    </Stack>
  );
}

const columnsOf = (report: Report): Column<string[]>[] =>
  report.columns.map((title, index) => [title, (row) => row[index]]);

interface Rights {
  canExport: boolean;
  canReview: boolean;
  canSeeAll: boolean;
}

function Actions(props: Rights & { onExport: () => void }): React.JSX.Element {
  return (
    <>
      {props.canReview && (
        <Button component={Link} to={AppRoutes.ReviewPack}>
          Review pack
        </Button>
      )}
      {props.canExport && (
        <>
          <PdfButton />
          <Button variant="contained" onClick={props.onExport}>
            Export CSV
          </Button>
        </>
      )}
    </>
  );
}

export function ReportsPage(props: Rights): React.JSX.Element {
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
  return (
    <Page title="Reports" actions={<Actions {...props} onExport={save} />}>
      <Filters range={range} canSeeAll={props.canSeeAll} onChange={setRange} />
      <Loaded query={report}>
        {(data) => <DataTable label="Report" rows={data.rows} columns={columnsOf(data)} />}
      </Loaded>
    </Page>
  );
}
