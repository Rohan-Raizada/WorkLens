import { useMutation, useQueryClient } from '@tanstack/react-query';
import { setCategoryActive, type Category } from '@/features/categories/categoriesApi';
import { ConfirmActionDialog } from '@/shared/components/ConfirmActionDialog';
import { CategoryMessages } from '@/shared/constants/categoryMessages';

export function CategoryStatusDialog(props: {
  category: Category;
  onClose: () => void;
}): React.JSX.Element {
  const { category } = props;
  const queries = useQueryClient();
  const action = useMutation({
    mutationFn: async () => {
      await setCategoryActive(category, !category.isActive);
      await queries.invalidateQueries();
      props.onClose();
    },
  });
  const verb = category.isActive ? 'deactivate' : 'activate';
  return (
    <ConfirmActionDialog
      title={`${CategoryMessages[verb]} ${category.name}?`}
      detail={CategoryMessages[`${verb}Detail`]}
      confirmLabel={CategoryMessages[verb]}
      isPending={action.isPending}
      error={action.error}
      onConfirm={() => {
        action.mutate();
      }}
      onClose={props.onClose}
    />
  );
}
