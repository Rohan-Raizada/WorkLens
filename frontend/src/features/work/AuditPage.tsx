import { Button, Stack, Typography } from '@mui/material';
import { useState } from 'react';
import { useApi } from './data';
import { DataTable, type Column } from './DataTable';
import { Input } from './Input';
import { Loaded, Page } from './kit';

interface AuditRow {
  id: string;
  atUtc: string;
  actor: string;
  entity: string;
  action: string;
  oldValues: string | null;
  newValues: string | null;
}

const PAGE_SIZE = 50;

const clip = (value: string | null): string => (value ?? '').slice(0, 160);

const columns: Column<AuditRow>[] = [
  ['When', (row) => new Date(row.atUtc).toLocaleString()],
  ['Who', (row) => row.actor],
  ['Record', (row) => row.entity],
  ['Action', (row) => row.action],
  ['Before', (row) => clip(row.oldValues)],
  ['After', (row) => clip(row.newValues)],
];

function Pager(props: {
  page: number;
  total: number;
  onPage: (page: number) => void;
}): React.JSX.Element {
  const { page, total } = props;
  const go = (next: number) => () => {
    props.onPage(next);
  };
  return (
    <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
      <Button disabled={page === 1} onClick={go(page - 1)}>
        Previous
      </Button>
      <Typography>{`Page ${String(page)} · ${String(total)} entries`}</Typography>
      <Button disabled={page * PAGE_SIZE >= total} onClick={go(page + 1)}>
        Next
      </Button>
    </Stack>
  );
}

export function AuditPage(): React.JSX.Element {
  const [filter, setFilter] = useState({ page: 1, entity: '' });
  const path = `/overview/audit?page=${String(filter.page)}&entity=${encodeURIComponent(filter.entity)}`;
  const audit = useApi<{ totalCount: number; items: AuditRow[] }>(path);
  const onPage = (page: number): void => {
    setFilter({ ...filter, page });
  };
  return (
    <Page title="Audit log">
      <Stack direction="row">
        <Input
          field={{ name: 'entity', label: 'Record type, e.g. Employee' }}
          value={filter.entity}
          onChange={(entity) => {
            setFilter({ page: 1, entity });
          }}
        />
      </Stack>
      <Loaded query={audit}>
        {(data) => (
          <>
            <DataTable label="Audit log" rows={data.items} columns={columns} />
            <Pager page={filter.page} total={data.totalCount} onPage={onPage} />
          </>
        )}
      </Loaded>
    </Page>
  );
}
