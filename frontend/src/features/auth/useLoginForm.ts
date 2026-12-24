import { zodResolver } from '@hookform/resolvers/zod';
import { useState, type BaseSyntheticEvent } from 'react';
import { useForm, type UseFormReturn } from 'react-hook-form';
import { useAuth } from '@/features/auth/AuthContext';
import { loginSchema, type LoginForm } from '@/features/auth/schemas';
import { errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor } from '@/shared/constants/messages';

interface LoginFormState {
  form: UseFormReturn<LoginForm>;
  error: string | null;
  submit: (event: BaseSyntheticEvent) => Promise<void>;
}

export function useLoginForm(): LoginFormState {
  const { signIn } = useAuth();
  const [error, setError] = useState<string | null>(null);
  const form = useForm<LoginForm>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: '', password: '' },
  });

  const submit = form.handleSubmit(async ({ email, password }) => {
    setError(null);
    try {
      await signIn(email, password);
    } catch (failure) {
      setError(errorMessageFor(errorCodeOf(failure)));
      form.resetField('password');
      form.setFocus('email');
    }
  });

  return { form, error, submit };
}
