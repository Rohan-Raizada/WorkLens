import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { DataTable, type Column } from './DataTable';

const columns: Column<string>[] = [['Name', (row) => row]];
const header = (): HTMLElement | null => screen.queryByRole('columnheader', { name: 'Action' });

describe('DataTable actions', () => {
  it('has no Action column when no row offers anything', () => {
    render(<DataTable label="People" rows={['a']} columns={columns} actions={() => false} />);

    expect(header()).toBeNull();
  });

  it('has the column when at least one row offers something', () => {
    const actions = (row: string): React.ReactNode => row === 'b' && <button>Go</button>;
    render(<DataTable label="People" rows={['a', 'b']} columns={columns} actions={actions} />);

    expect(header()).not.toBeNull();
  });
});
