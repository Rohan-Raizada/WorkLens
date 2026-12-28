import { Pager } from '@/shared/components/Pager';
import { Stack } from '@mui/material';
import { useState } from 'react';
import { describeChanges } from './auditChanges';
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

const columns: Column<AuditRow>[] = [
  ['When', (row) => new Date(row.atUtc).toLocaleString()],
  ['Who', (row) => row.actor],
  ['Record', (row) => row.entity],
  ['Action', (row) => row.action],
  ['Before', (row) => describeChanges(row.oldValues)],
  ['After', (row) => describeChanges(row.newValues)],
];

function Entries(props: {
  data: { totalCount: number; items: AuditRow[] };
  page: number;
  onPage: (page: number) => void;
}): React.JSX.Element {
  return (
    <>
      <DataTable label="Audit log" rows={props.data.items} columns={columns} isPagedByServer />
      <Pager
        count={props.data.totalCount}
        page={props.page - 1}
        onChange={(index) => {
          props.onPage(index + 1);
        }}
      />
    </>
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
        {(data) => <Entries data={data} page={filter.page} onPage={onPage} />}
      </Loaded>
    </Page>
  );
}
