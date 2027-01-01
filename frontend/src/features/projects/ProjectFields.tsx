import { Stack, TextField } from '@mui/material';
import { OwnerField, TypeField } from '@/features/projects/ProjectChoiceFields';
import { ProjectDateFields } from '@/features/projects/ProjectDateFields';
import type { FieldsProps } from '@/features/projects/projectForm';
import { ProjectMessages } from '@/shared/constants/projectMessages';

type Props = FieldsProps & {
  isExisting: boolean;
  canChooseOwner: boolean;
  currentOwner: string | null;
};

function NameFields({ values, change, isExisting }: Props): React.JSX.Element {
  return (
    <>
      <TextField
        label={ProjectMessages.name}
        slotProps={{ htmlInput: { maxLength: 100 } }}
        required
        value={values.name}
        onChange={(event) => {
          change({ name: event.target.value });
        }}
      />
      <TextField
        label={ProjectMessages.code}
        required
        disabled={isExisting}
        helperText={ProjectMessages.codeHelp}
        value={values.code}
        onChange={(event) => {
          change({ code: event.target.value.toUpperCase() });
        }}
      />
    </>
  );
}

function DetailFields({ values, change }: FieldsProps): React.JSX.Element {
  return (
    <>
      <TextField
        label={ProjectMessages.description}
        slotProps={{ htmlInput: { maxLength: 2000 } }}
        multiline
        minRows={2}
        value={values.description ?? ''}
        onChange={(event) => {
          change({ description: event.target.value || null });
        }}
      />
      <TextField
        label={ProjectMessages.estimate}
        type="number"
        value={values.estimatedHours ?? ''}
        onChange={(event) => {
          const text = event.target.value;
          change({ estimatedHours: text === '' ? null : Number(text) });
        }}
      />
    </>
  );
}

export function ProjectFields(props: Props): React.JSX.Element {
  return (
    <Stack spacing={2} sx={{ pt: 1 }}>
      <NameFields {...props} />
      <TypeField {...props} />
      <ProjectDateFields {...props} />
      <DetailFields {...props} />
      {props.canChooseOwner && <OwnerField {...props} />}
    </Stack>
  );
}
