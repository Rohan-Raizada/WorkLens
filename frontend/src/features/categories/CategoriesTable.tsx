import { Block, CheckCircle, Edit } from '@mui/icons-material';
import {
  Chip,
  IconButton,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Tooltip,
} from '@mui/material';
import type { Category } from '@/features/categories/categoriesApi';
import { CategoryMessages } from '@/shared/constants/categoryMessages';

interface TableProps {
  categories: Category[];
  onEdit: (category: Category) => void;
  onToggle: (category: Category) => void;
}

function Action(props: {
  label: string;
  icon: React.JSX.Element;
  onClick: () => void;
}): React.JSX.Element {
  return (
    <Tooltip title={props.label}>
      <IconButton aria-label={props.label} onClick={props.onClick}>
        {props.icon}
      </IconButton>
    </Tooltip>
  );
}

function RowActions(props: TableProps & { category: Category }): React.JSX.Element {
  const { category } = props;
  const label = category.isActive
    ? CategoryMessages.deactivateFor(category.name)
    : CategoryMessages.activateFor(category.name);
  return (
    <>
      <Action
        label={CategoryMessages.editFor(category.name)}
        icon={<Edit />}
        onClick={() => {
          props.onEdit(category);
        }}
      />
      <Action
        label={label}
        icon={category.isActive ? <Block /> : <CheckCircle />}
        onClick={() => {
          props.onToggle(category);
        }}
      />
    </>
  );
}

function CategoryRow(props: TableProps & { category: Category }): React.JSX.Element {
  const { category } = props;
  const status = category.isActive ? CategoryMessages.active : CategoryMessages.inactive;
  return (
    <TableRow hover>
      <TableCell>{category.sortOrder}</TableCell>
      <TableCell>{category.code}</TableCell>
      <TableCell>{category.name}</TableCell>
      <TableCell>
        <Chip size="small" label={status} />
      </TableCell>
      <TableCell align="right">
        <RowActions {...props} />
      </TableCell>
    </TableRow>
  );
}

const HEADINGS = [
  CategoryMessages.order,
  CategoryMessages.code,
  CategoryMessages.name,
  CategoryMessages.status,
];

export function CategoriesTable(props: TableProps): React.JSX.Element {
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={CategoryMessages.title}>
        <TableHead>
          <TableRow>
            {HEADINGS.map((heading) => (
              <TableCell key={heading}>{heading}</TableCell>
            ))}
            <TableCell align="right">{CategoryMessages.actions}</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>
          {props.categories.map((category) => (
            <CategoryRow key={category.id} category={category} {...props} />
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}
