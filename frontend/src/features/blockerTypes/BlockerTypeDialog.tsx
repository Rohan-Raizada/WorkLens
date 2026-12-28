import { Stack, TextField } from '@mui/material';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import {
  saveBlockerType,
  type BlockerType,
  type BlockerTypeInput,
} from '@/features/blockerTypes/blockerTypesApi';
import { FormDialog } from '@/shared/components/FormDialog';
import { BlockerTypeMessages, ReferenceMessages } from '@/shared/constants/referenceMessages';

function Fields(props: {
  values: BlockerTypeInput;
  isExisting: boolean;
  onChange: (values: BlockerTypeInput) => void;
}): React.JSX.Element {
  const { values, onChange } = props;
  return (
    <Stack spacing={2} sx={{ pt: 1 }}>
      <TextField
        label={ReferenceMessages.code}
        required
        disabled={props.isExisting}
        helperText={ReferenceMessages.codeHelp}
        value={values.code}
        onChange={(event) => {
          onChange({ ...values, code: event.target.value.toUpperCase() });
        }}
      />
      <TextField
        label={ReferenceMessages.name}
        slotProps={{ htmlInput: { maxLength: 60 } }}
        required
        value={values.name}
        onChange={(event) => {
          onChange({ ...values, name: event.target.value });
        }}
      />
    </Stack>
  );
}

export function BlockerTypeDialog(props: {
  type: BlockerType | null;
  onClose: () => void;
}): React.JSX.Element {
  const { type, onClose } = props;
  const [values, setValues] = useState({ code: type?.code ?? '', name: type?.name ?? '' });
  const queries = useQueryClient();
  const save = useMutation({
    mutationFn: async () => {
      await saveBlockerType(type, values);
      await queries.invalidateQueries();
      onClose();
    },
  });
  return (
    <FormDialog
      title={type === null ? BlockerTypeMessages.newType : type.name}
      saveLabel={ReferenceMessages.save}
      canSave={/^[A-Z][A-Z0-9_]{1,39}$/.test(values.code) && values.name.trim().length > 1}
      isSaving={save.isPending}
      error={save.error}
      onSave={save.mutate}
      onClose={onClose}
    >
      <Fields values={values} isExisting={type !== null} onChange={setValues} />
    </FormDialog>
  );
}
