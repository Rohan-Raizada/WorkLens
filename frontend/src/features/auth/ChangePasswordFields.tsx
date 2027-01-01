import { useWatch, type UseFormReturn } from 'react-hook-form';
import { PasswordChecklist } from '@/features/auth/PasswordChecklist';
import type { PasswordOwner } from '@/features/auth/passwordRules';
import type { ChangePasswordForm } from '@/features/auth/schemas';
import { PasswordField } from '@/shared/components/PasswordField';
import { Messages } from '@/shared/constants/messages';

interface FieldsProps {
  form: UseFormReturn<ChangePasswordForm>;
  owner: PasswordOwner;
}

export function ChangePasswordFields({ form, owner }: FieldsProps): React.JSX.Element {
  const { register, formState, control } = form;
  const newPassword = useWatch({ control, name: 'newPassword' });
  return (
    <>
      <PasswordField
        label={Messages.currentPassword}
        autoComplete="current-password"
        registration={register('currentPassword')}
        error={formState.errors.currentPassword?.message}
      />
      <PasswordField
        label={Messages.newPassword}
        autoComplete="new-password"
        registration={register('newPassword')}
        error={formState.errors.newPassword?.message}
      />
      <PasswordChecklist password={newPassword} owner={owner} />
      <PasswordField
        label={Messages.confirmPassword}
        autoComplete="new-password"
        registration={register('confirmPassword')}
        error={formState.errors.confirmPassword?.message}
      />
    </>
  );
}
