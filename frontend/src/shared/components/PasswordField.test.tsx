import { render } from '@testing-library/react';
import { PasswordField } from '@/shared/components/PasswordField';

const registration = {
  name: 'password',
  onChange: () => Promise.resolve(),
  onBlur: () => Promise.resolve(),
  ref: () => undefined,
};

describe('password field', () => {
  it("hides the browser's own reveal button, so there is only one eye", () => {
    render(
      <PasswordField label="Password" autoComplete="new-password" registration={registration} />,
    );

    expect(document.head).toHaveTextContent('::-ms-reveal');
  });
});
