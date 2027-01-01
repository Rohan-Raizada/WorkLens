import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, useLocation } from 'react-router';
import { describe, expect, it, vi } from 'vitest';
import { ResetPasswordPage } from './ResetPasswordPage';

const CHOSEN = 'Fresh-Secret-456?';
const mutate = vi.fn();
vi.mock('@/features/work/data', () => ({
  useAct: () => ({ mutate, error: null, isSuccess: false, isPending: false }),
}));

function Address(): React.JSX.Element {
  const { hash } = useLocation();
  return <output data-testid="hash">{hash}</output>;
}

describe('ResetPasswordPage', () => {
  it('reads the token from the fragment and removes it from the address', async () => {
    render(
      <MemoryRouter initialEntries={['/reset-password#token=abc%2B123']}>
        <ResetPasswordPage />
        <Address />
      </MemoryRouter>,
    );

    expect(screen.getByTestId('hash')).toHaveTextContent('');
    await userEvent.type(screen.getByLabelText(/new password/i), CHOSEN);
    await userEvent.click(screen.getByRole('button', { name: /change password/i }));

    expect(mutate).toHaveBeenCalledWith(
      expect.objectContaining({ body: { token: 'abc+123', newPassword: CHOSEN } }),
    );
  });
});
