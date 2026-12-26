import { useSearchParams } from 'react-router';

export interface EmployeeFilterValues {
  q: string;
  teamId: string;
  roleId: string;
  status: string;
  sort: string;
}

export interface EmployeeFilterState {
  filters: EmployeeFilterValues;
  page: number;
  change: (change: Partial<EmployeeFilterValues>) => void;
  goTo: (page: number) => void;
  clear: () => void;
}

/** The address with some values set, and empty ones removed. */
function withValues(current: URLSearchParams, values: Record<string, string>): URLSearchParams {
  const next = new URLSearchParams(current);
  Object.entries(values).forEach(([key, value]) => {
    if (value === '') next.delete(key);
    else next.set(key, value);
  });
  return next;
}

/** The directory filters and page, kept in the address so that they survive a reload. */
export function useEmployeeFilters(): EmployeeFilterState {
  const [params, setParams] = useSearchParams();
  const read = (key: string): string => params.get(key) ?? '';
  const set = (values: Record<string, string>): void => {
    setParams((current) => withValues(current, values), { replace: true });
  };
  return {
    filters: {
      q: read('q'),
      teamId: read('teamId'),
      roleId: read('roleId'),
      status: read('status'),
      sort: read('sort'),
    },
    page: Number(read('page')) || 1,
    change: (change) => {
      set({ ...change, page: '' });
    },
    goTo: (page) => {
      set({ page: page.toString() });
    },
    clear: () => {
      setParams({}, { replace: true });
    },
  };
}
