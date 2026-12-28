import { useState } from 'react';

/** Rows on one page of any list. */
export const PAGE_SIZE = 10;

export interface Paged<T> {
  shown: T[];
  /** Position of the first shown row in the whole list. */
  start: number;
  pager: { count: number; page: number; onChange: (page: number) => void };
}

/** One page of a list that is already loaded. */
export function usePaged<T>(rows: T[]): Paged<T> {
  const [wanted, setPage] = useState(0);
  const page = Math.min(wanted, Math.max(0, Math.ceil(rows.length / PAGE_SIZE) - 1));
  const start = page * PAGE_SIZE;
  return {
    shown: rows.slice(start, start + PAGE_SIZE),
    start,
    pager: { count: rows.length, page, onChange: setPage },
  };
}
