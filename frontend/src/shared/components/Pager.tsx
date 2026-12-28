import { TablePagination } from '@mui/material';
import { PAGE_SIZE } from '@/shared/usePaged';

/** "1-10 of 34" with previous and next; the page is counted from zero. */
export function Pager(props: {
  count: number;
  page: number;
  onChange: (page: number) => void;
}): React.JSX.Element | null {
  if (props.count === 0) return null;
  return (
    <TablePagination
      component="div"
      count={props.count}
      page={props.page}
      rowsPerPage={PAGE_SIZE}
      rowsPerPageOptions={[PAGE_SIZE]}
      onPageChange={(_, next) => {
        props.onChange(next);
      }}
    />
  );
}
