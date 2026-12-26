import { ArrowDownward, ArrowUpward, Block, CheckCircle, Edit } from '@mui/icons-material';
import { Chip, TableCell, TableRow } from '@mui/material';
import type { BlockerType } from '@/features/blockerTypes/blockerTypesApi';
import { RowAction } from '@/shared/components/RowAction';
import { ReferenceMessages } from '@/shared/constants/referenceMessages';

export interface RowProps {
  type: BlockerType;
  isFirst: boolean;
  isLast: boolean;
  onEdit: (type: BlockerType) => void;
  onToggle: (type: BlockerType) => void;
  onMove: (type: BlockerType, step: -1 | 1) => void;
}

function MoveActions({ type, isFirst, isLast, onMove }: RowProps): React.JSX.Element {
  return (
    <>
      <RowAction
        label={ReferenceMessages.upFor(type.name)}
        icon={<ArrowUpward />}
        disabled={isFirst}
        onClick={() => {
          onMove(type, -1);
        }}
      />
      <RowAction
        label={ReferenceMessages.downFor(type.name)}
        icon={<ArrowDownward />}
        disabled={isLast}
        onClick={() => {
          onMove(type, 1);
        }}
      />
    </>
  );
}

function EditActions({ type, onEdit, onToggle }: RowProps): React.JSX.Element {
  const toggle = type.isActive ? 'deactivateFor' : 'activateFor';
  return (
    <>
      <RowAction
        label={ReferenceMessages.editFor(type.name)}
        icon={<Edit />}
        onClick={() => {
          onEdit(type);
        }}
      />
      <RowAction
        label={ReferenceMessages[toggle](type.name)}
        icon={type.isActive ? <Block /> : <CheckCircle />}
        onClick={() => {
          onToggle(type);
        }}
      />
    </>
  );
}

export function BlockerTypeRow(props: RowProps): React.JSX.Element {
  const { type } = props;
  return (
    <TableRow hover>
      <TableCell>{type.name}</TableCell>
      <TableCell>{type.code}</TableCell>
      <TableCell>
        <Chip
          size="small"
          label={type.isActive ? ReferenceMessages.active : ReferenceMessages.inactive}
        />
      </TableCell>
      <TableCell sx={{ whiteSpace: 'nowrap' }}>
        <MoveActions {...props} />
      </TableCell>
      <TableCell sx={{ whiteSpace: 'nowrap' }}>
        <EditActions {...props} />
      </TableCell>
    </TableRow>
  );
}
