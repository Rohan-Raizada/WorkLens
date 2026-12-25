import { Stack, TextField } from '@mui/material';
import type { CategoryInput } from '@/features/categories/categoriesApi';
import { CategoryMessages } from '@/shared/constants/categoryMessages';

interface FieldsProps {
  values: CategoryInput;
  isExisting: boolean;
  change: (patch: Partial<CategoryInput>) => void;
}

const CODE_PATTERN = /^[A-Z][A-Z0-9_]{1,39}$/;

export const isValidCategory = (values: CategoryInput): boolean =>
  CODE_PATTERN.test(values.code) && values.name.trim().length > 1;

function CodeField({ values, isExisting, change }: FieldsProps): React.JSX.Element {
  const isWrong = values.code !== '' && !CODE_PATTERN.test(values.code);
  return (
    <TextField
      label={CategoryMessages.code}
      required
      disabled={isExisting}
      error={isWrong}
      helperText={isWrong ? CategoryMessages.codeInvalid : CategoryMessages.codeHelp}
      value={values.code}
      onChange={(event) => {
        change({ code: event.target.value.toUpperCase() });
      }}
    />
  );
}

function OrderField({ values, change }: FieldsProps): React.JSX.Element {
  return (
    <TextField
      label={CategoryMessages.order}
      type="number"
      value={values.sortOrder}
      onChange={(event) => {
        change({ sortOrder: Number(event.target.value) });
      }}
    />
  );
}

export function CategoryFields(props: FieldsProps): React.JSX.Element {
  const { values, change } = props;
  return (
    <Stack spacing={2} sx={{ pt: 1 }}>
      <CodeField {...props} />
      <TextField
        label={CategoryMessages.name}
        required
        value={values.name}
        onChange={(event) => {
          change({ name: event.target.value });
        }}
      />
      <TextField
        label={CategoryMessages.description}
        value={values.description}
        onChange={(event) => {
          change({ description: event.target.value });
        }}
      />
      <OrderField {...props} />
    </Stack>
  );
}
