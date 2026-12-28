import { Pager } from '@/shared/components/Pager';
import { usePaged } from '@/shared/usePaged';
import {
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
} from '@mui/material';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { BlockerTypeRow } from '@/features/blockerTypes/BlockerTypeRow';
import { reorderBlockerTypes, type BlockerType } from '@/features/blockerTypes/blockerTypesApi';
import { BlockerTypeMessages, ReferenceMessages } from '@/shared/constants/referenceMessages';

const HEADINGS = [
  ReferenceMessages.name,
  ReferenceMessages.code,
  ReferenceMessages.status,
  BlockerTypeMessages.order,
  ReferenceMessages.actions,
];

/** The ids with one type moved a single place. */
function movedIds(types: BlockerType[], type: BlockerType, step: -1 | 1): string[] {
  const ids = types.map((entry) => entry.id);
  const from = ids.indexOf(type.id);
  ids.splice(from, 1);
  ids.splice(from + step, 0, type.id);
  return ids;
}

interface TableProps {
  types: BlockerType[];
  onEdit: (type: BlockerType) => void;
  onToggle: (type: BlockerType) => void;
}

function Rows(props: TableProps & { shown: BlockerType[]; start: number }): React.JSX.Element {
  const queries = useQueryClient();
  const reorder = useMutation({
    meta: { showError: true },
    mutationFn: async (ids: string[]) => {
      await reorderBlockerTypes(ids);
      await queries.invalidateQueries();
    },
  });
  return (
    <TableBody>
      {props.shown.map((type, index) => (
        <BlockerTypeRow
          key={type.id}
          type={type}
          isFirst={props.start + index === 0}
          isLast={props.start + index === props.types.length - 1}
          onEdit={props.onEdit}
          onToggle={props.onToggle}
          onMove={(moved, step) => {
            reorder.mutate(movedIds(props.types, moved, step));
          }}
        />
      ))}
    </TableBody>
  );
}

export function BlockerTypesTable(props: TableProps): React.JSX.Element {
  const paged = usePaged(props.types);
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={BlockerTypeMessages.title}>
        <TableHead>
          <TableRow>
            {HEADINGS.map((heading) => (
              <TableCell
                key={heading}
                align={heading === ReferenceMessages.actions ? 'right' : 'left'}
              >
                {heading}
              </TableCell>
            ))}
          </TableRow>
        </TableHead>
        <Rows {...props} shown={paged.shown} start={paged.start} />
      </Table>
      <Pager {...paged.pager} />
    </TableContainer>
  );
}
