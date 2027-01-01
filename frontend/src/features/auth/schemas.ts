import { z } from 'zod';
import { Messages } from '@/shared/constants/messages';

export const loginSchema = z.object({
  email: z.string().trim().pipe(z.email(Messages.emailRequired)),
  password: z.string().min(1, Messages.passwordRequired),
});

export const changePasswordSchema = z
  .object({
    currentPassword: z.string().min(1, Messages.passwordRequired),
    newPassword: z.string().min(1, Messages.passwordRequired),
    confirmPassword: z.string(),
  })
  .refine((form) => form.newPassword === form.confirmPassword, {
    path: ['confirmPassword'],
    error: Messages.passwordsDiffer,
  });

export type LoginForm = z.infer<typeof loginSchema>;
export type ChangePasswordForm = z.infer<typeof changePasswordSchema>;
