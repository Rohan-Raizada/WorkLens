import { checkPassword } from '@/features/auth/passwordRules';

const owner = { email: 'meera.nair@worklens.test', displayName: 'Meera Nair', minLength: 12 };
const unmet = (password: string): string[] =>
  checkPassword(password, owner)
    .filter((rule) => !rule.isMet)
    .map((rule) => rule.code);

describe('checkPassword', () => {
  it('meets every rule with a strong password', () => {
    expect(unmet('Replacement-5678?')).toEqual([]);
  });

  it('names each rule that is not met', () => {
    expect(unmet('meera')).toEqual([
      'MIN_LENGTH',
      'REQUIRES_UPPER',
      'REQUIRES_DIGIT',
      'REQUIRES_SYMBOL',
      'CONTAINS_USER_INFO',
    ]);
  });
});
