import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle } from '@mui/material';
import { useMutation, useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { useState } from 'react';
import {
  saveCategory,
  type Category,
  type CategoryInput,
} from '@/features/categories/categoriesApi';
import { CategoryFields, isValidCategory } from '@/features/categories/CategoryFields';
import { errorCodeOf } from '@/shared/api/ApiError';
import { CategoryMessages } from '@/shared/constants/categoryMessages';
import { errorMessageFor, Messages } from '@/shared/constants/messages';

interface DialogProps {
  category: Category | null;
  nextOrder: number;
  onClose: () => void;
}

interface CategoryForm {
  values: CategoryInput;
  change: (patch: Partial<CategoryInput>) => void;
  save: UseMutationResult<void, Error, void>;
}

function useCategoryForm({ category, nextOrder, onClose }: DialogProps): CategoryForm {
  const [values, setValues] = useState<CategoryInput>(() => ({
    code: category?.code ?? '',
    name: category?.name ?? '',
    description: category?.description ?? '',
    sortOrder: category?.sortOrder ?? nextOrder,
  }));
  const queries = useQueryClient();
  const save = useMutation({
    mutationFn: async () => {
      await saveCategory(category, values);
      await queries.invalidateQueries();
      onClose();
    },
  });
  const change = (patch: Partial<CategoryInput>): void => {
    setValues((current) => ({ ...current, ...patch }));
  };
  return { values, change, save };
}

export function CategoryDialog(props: DialogProps): React.JSX.Element {
  const { category, onClose } = props;
  const { values, change, save } = useCategoryForm(props);
  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="xs">
      <DialogTitle>{category === null ? CategoryMessages.newCategory : category.name}</DialogTitle>
      <DialogContent>
        {save.isError && <Alert severity="error">{errorMessageFor(errorCodeOf(save.error))}</Alert>}
        <CategoryFields values={values} change={change} isExisting={category !== null} />
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>{Messages.cancel}</Button>
        <Button
          variant="contained"
          disabled={!isValidCategory(values)}
          loading={save.isPending}
          onClick={() => {
            save.mutate();
          }}
        >
          {CategoryMessages.save}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
