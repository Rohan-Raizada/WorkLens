import { Pager } from '@/shared/components/Pager';
import { usePaged } from '@/shared/usePaged';
import { RowMenu } from '@/shared/components/RowMenu';
import {
  Chip,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
} from '@mui/material';
import type { Category } from '@/features/categories/categoriesApi';
import { CategoryMessages } from '@/shared/constants/categoryMessages';

interface TableProps {
  categories: Category[];
  onEdit: (category: Category) => void;
  onToggle: (category: Category) => void;
}

function RowActions(props: TableProps & { category: Category }): React.JSX.Element {
  const { category } = props;
  return (
    <RowMenu
      name={category.name}
      choices={[
        {
          label: 'Edit',
          onClick: () => {
            props.onEdit(category);
          },
        },
        {
          label: category.isActive ? 'Deactivate' : 'Activate',
          onClick: () => {
            props.onToggle(category);
          },
        },
      ]}
    />
  );
}

function CategoryRow(props: TableProps & { category: Category }): React.JSX.Element {
  const { category } = props;
  const status = category.isActive ? CategoryMessages.active : CategoryMessages.inactive;
  return (
    <TableRow hover>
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

const HEADINGS = [CategoryMessages.code, CategoryMessages.name, CategoryMessages.status];

export function CategoriesTable(props: TableProps): React.JSX.Element {
  const paged = usePaged(props.categories);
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
          {paged.shown.map((category) => (
            <CategoryRow key={category.id} category={category} {...props} />
          ))}
        </TableBody>
      </Table>
      <Pager {...paged.pager} />
    </TableContainer>
  );
}
