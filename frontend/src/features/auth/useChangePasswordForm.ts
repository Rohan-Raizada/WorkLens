import { zodResolver } from '@hookform/resolvers/zod';
import { useState, type BaseSyntheticEvent } from 'react';
import { useForm, type UseFormReturn } from 'react-hook-form';
import { useNavigate } from 'react-router';
import { useAuth } from '@/features/auth/AuthContext';
import { changePasswordSchema, type ChangePasswordForm } from '@/features/auth/schemas';
import { ApiError, errorCodeOf } from '@/shared/api/ApiError';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { errorMessageFor, violationMessages } from '@/shared/constants/messages';

interface ChangePasswordState {
  form: UseFormReturn<ChangePasswordForm>;
  error: string | null;
  submit: (event: BaseSyntheticEvent) => Promise<void>;
}

function describeFailure(failure: unknown): string {
  const violations = failure instanceof ApiError ? (failure.fieldErrors['newPassword'] ?? []) : [];
  const details = violations.map(({ code }) => violationMessages[code] ?? '');
  return [errorMessageFor(errorCodeOf(failure)), ...details].join(' ').trim();
}

export function useChangePasswordForm(): ChangePasswordState {
  const { updatePassword } = useAuth();
  const navigate = useNavigate();
  const [error, setError] = useState<string | null>(null);
  const form = useForm<ChangePasswordForm>({
    resolver: zodResolver(changePasswordSchema),
    defaultValues: { currentPassword: '', newPassword: '', confirmPassword: '' },
  });

  const submit = form.handleSubmit(async ({ currentPassword, newPassword }) => {
    setError(null);
    try {
      await updatePassword({ currentPassword, newPassword });
      await navigate(AppRoutes.Dashboard);
    } catch (failure) {
      setError(describeFailure(failure));
    }
  });

  return { form, error, submit };
}
