import { Section } from '@/shared/components/Section';
import { Stack, Typography } from '@mui/material';
import { useState } from 'react';
import { today, useApi, useLookup } from './data';
import { DataTable, type Column } from './DataTable';
import { Input } from './Input';
import { Loaded, Page } from './kit';
import { PdfButton } from './PdfButton';

interface Section {
  title: string;
  table: { columns: string[]; rows: string[][] };
}

interface Pack {
  employeeName: string;
  from: string;
  to: string;
  sections: Section[];
}

interface Choice {
  employeeId: string;
  from: string;
  to: string;
}

const columnsOf = (columns: string[]): Column<string[]>[] =>
  columns.map((title, index) => [title, (row) => row[index]]);

function Sections({ pack }: { pack: Pack }): React.JSX.Element {
  return (
    <Stack spacing={3}>
      <Typography>{`${pack.employeeName}, ${pack.from} to ${pack.to}`}</Typography>
      {pack.sections.map((section) => (
        <Section key={section.title} title={section.title}>
          <DataTable
            label={section.title}
            rows={section.table.rows}
            columns={columnsOf(section.table.columns)}
          />
        </Section>
      ))}
    </Stack>
  );
}

function Pickers(props: { choice: Choice; onChange: (choice: Choice) => void }): React.JSX.Element {
  const people = useLookup('people');
  const set = (name: keyof Choice) => (value: string) => {
    props.onChange({ ...props.choice, [name]: value });
  };
  return (
    <Stack className="no-print" direction="row" spacing={2} useFlexGap sx={{ flexWrap: 'wrap' }}>
      <Input
        field={{ name: 'employee', label: 'Employee', type: 'select', options: people }}
        value={props.choice.employeeId}
        onChange={set('employeeId')}
      />
      <Input
        field={{ name: 'from', label: 'From', type: 'date' }}
        value={props.choice.from}
        onChange={set('from')}
      />
      <Input
        field={{ name: 'to', label: 'To', type: 'date' }}
        value={props.choice.to}
        onChange={set('to')}
      />
    </Stack>
  );
}

export function ReviewPackPage({ canExport }: { canExport: boolean }): React.JSX.Element {
  const [choice, setChoice] = useState<Choice>(() => ({
    employeeId: '',
    from: `${today().slice(0, 4)}-01-01`,
    to: today(),
  }));
  const isReady = choice.employeeId !== '' && choice.from !== '' && choice.to !== '';
  const path = `/insights/review/${choice.employeeId}?from=${choice.from}&to=${choice.to}`;
  const pack = useApi<Pack>(path, isReady);
  return (
    <Page title="Review pack" actions={canExport && <PdfButton />}>
      <Pickers choice={choice} onChange={setChoice} />
      {isReady && <Loaded query={pack}>{(data) => <Sections pack={data} />}</Loaded>}
    </Page>
  );
}
