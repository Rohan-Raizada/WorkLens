import type { ActivityType, ActivityTypeInput } from '@/features/activityTypes/activityTypesApi';

export interface FieldsProps {
  values: ActivityTypeInput;
  change: (patch: Partial<ActivityTypeInput>) => void;
}

export const CODE_PATTERN = /^[A-Z][A-Z0-9_]{1,39}$/;

const NEW_TYPE: ActivityTypeInput = {
  code: '',
  name: '',
  bucket: 'CompanyActivity',
  defaultWorkCategoryId: null,
  countsAsWork: true,
  mandatory: false,
  nonBillable: true,
  defaultDurationMinutes: null,
};

/** Only the editable fields, so an update never sends the id or version in the body. */
const inputOf = (type: ActivityType): ActivityTypeInput => ({
  code: type.code,
  name: type.name,
  bucket: type.bucket,
  defaultWorkCategoryId: type.defaultWorkCategoryId,
  countsAsWork: type.countsAsWork,
  mandatory: type.mandatory,
  nonBillable: type.nonBillable,
  defaultDurationMinutes: type.defaultDurationMinutes,
});

export const initialValues = (type: ActivityType | null): ActivityTypeInput =>
  type === null ? { ...NEW_TYPE } : inputOf(type);

const isValidDuration = (minutes: number | null): boolean =>
  minutes === null || (minutes >= 15 && minutes <= 1440 && minutes % 5 === 0);

export const isValidActivityType = (values: ActivityTypeInput): boolean =>
  CODE_PATTERN.test(values.code) &&
  values.name.trim().length > 1 &&
  isValidDuration(values.defaultDurationMinutes);
