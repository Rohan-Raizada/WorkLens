import { MenuItem, TextField } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import {
  BUCKETS,
  listCategoryOptions,
  type Bucket,
} from '@/features/activityTypes/activityTypesApi';
import type { FieldsProps } from '@/features/activityTypes/activityTypeForm';
import { ActivityTypeMessages } from '@/shared/constants/activityTypeMessages';

function BucketField({ values, change }: FieldsProps): React.JSX.Element {
  return (
    <TextField
      select
      label={ActivityTypeMessages.bucket}
      value={values.bucket}
      onChange={(event) => {
        change({ bucket: event.target.value as Bucket });
      }}
    >
      {BUCKETS.map((bucket) => (
        <MenuItem key={bucket} value={bucket}>
          {ActivityTypeMessages.buckets[bucket]}
        </MenuItem>
      ))}
    </TextField>
  );
}

function CategoryField({ values, change }: FieldsProps): React.JSX.Element {
  const options = useQuery({ queryKey: ['categories', 'options'], queryFn: listCategoryOptions });
  // A retired category stays visible while it is the chosen one.
  const usable = (options.data ?? []).filter(
    (option) => option.isActive || option.id === values.defaultWorkCategoryId,
  );
  return (
    <TextField
      select
      label={ActivityTypeMessages.category}
      value={options.data === undefined ? '' : (values.defaultWorkCategoryId ?? '')}
      onChange={(event) => {
        change({ defaultWorkCategoryId: event.target.value || null });
      }}
    >
      <MenuItem value="">{ActivityTypeMessages.noCategory}</MenuItem>
      {usable.map((option) => (
        <MenuItem key={option.id} value={option.id}>
          {option.name}
        </MenuItem>
      ))}
    </TextField>
  );
}

export function ActivityChoiceFields(props: FieldsProps): React.JSX.Element {
  return (
    <>
      <BucketField {...props} />
      <CategoryField {...props} />
    </>
  );
}
