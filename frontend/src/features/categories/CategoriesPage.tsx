import { Add } from '@mui/icons-material';
import { Alert, Button, Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { listCategories, type Category } from '@/features/categories/categoriesApi';
import { CategoriesTable } from '@/features/categories/CategoriesTable';
import { CategoryDialog } from '@/features/categories/CategoryDialog';
import { CategoryStatusDialog } from '@/features/categories/CategoryStatusDialog';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { CategoryMessages } from '@/shared/constants/categoryMessages';

function Heading({ onNew }: { onNew: () => void }): React.JSX.Element {
  return (
    <Stack
      direction="row"
      spacing={2}
      sx={{ alignItems: 'center', justifyContent: 'space-between' }}
    >
      <Typography variant="h4" component="h1">
        {CategoryMessages.title}
      </Typography>
      <Button variant="contained" startIcon={<Add />} onClick={onNew}>
        {CategoryMessages.newCategory}
      </Button>
    </Stack>
  );
}

type Open = { kind: 'edit'; category: Category | null } | { kind: 'status'; category: Category };

interface DialogsProps {
  open: Open | null;
  nextOrder: number;
  onClose: () => void;
}

function Dialogs({ open, nextOrder, onClose }: DialogsProps): React.JSX.Element | null {
  if (open === null) return null;
  return open.kind === 'edit' ? (
    <CategoryDialog category={open.category} nextOrder={nextOrder} onClose={onClose} />
  ) : (
    <CategoryStatusDialog category={open.category} onClose={onClose} />
  );
}

function Categories({ categories }: { categories: Category[] }): React.JSX.Element {
  const [open, setOpen] = useState<Open | null>(null);
  const nextOrder = Math.max(0, ...categories.map((category) => category.sortOrder)) + 1;
  return (
    <Stack spacing={3}>
      <Heading
        onNew={() => {
          setOpen({ kind: 'edit', category: null });
        }}
      />
      {categories.length === 0 && <Alert severity="info">{CategoryMessages.empty}</Alert>}
      <CategoriesTable
        categories={categories}
        onEdit={(category) => {
          setOpen({ kind: 'edit', category });
        }}
        onToggle={(category) => {
          setOpen({ kind: 'status', category });
        }}
      />
      <Dialogs
        open={open}
        nextOrder={nextOrder}
        onClose={() => {
          setOpen(null);
        }}
      />
    </Stack>
  );
}

export function CategoriesPage(): React.JSX.Element {
  const categories = useQuery({ queryKey: ['categories'], queryFn: listCategories });
  if (categories.isError) return <LoadFailed onRetry={() => void categories.refetch()} />;
  if (categories.data === undefined) return <FullPageSpinner />;
  return <Categories categories={categories.data} />;
}
