import { zodResolver } from '@hookform/resolvers/zod';
import { useState, type BaseSyntheticEvent } from 'react';
import { useForm, type UseFormReturn } from 'react-hook-form';
import { useAuth } from '@/features/auth/AuthContext';
import { loginSchema, type LoginForm } from '@/features/auth/schemas';
import { useCountdown } from '@/features/auth/useCountdown';
import { ApiError, errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor, tooManyAttempts } from '@/shared/constants/messages';

interface LoginFormState {
  form: UseFormReturn<LoginForm>;
  error: string | null;
  isThrottled: boolean;
  submit: (event: BaseSyntheticEvent) => Promise<void>;
}

export function useLoginForm(): LoginFormState {
  const { signIn } = useAuth();
  const [error, setError] = useState<string | null>(null);
  const { secondsLeft, start } = useCountdown();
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
      start(failure instanceof ApiError ? failure.retryAfterSeconds : 0);
      form.resetField('password');
      form.setFocus('email');
    }
  });

  const isThrottled = secondsLeft > 0;
  return { form, error: isThrottled ? tooManyAttempts(secondsLeft) : error, isThrottled, submit };
}
