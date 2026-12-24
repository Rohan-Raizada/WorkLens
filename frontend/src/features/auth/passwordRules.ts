import { passwordRuleLabels } from '@/shared/constants/messages';

export interface PasswordOwner {
  email: string;
  displayName: string;
  minLength: number;
}

export interface PasswordRule {
  code: string;
  label: string;
  isMet: boolean;
}

const minUserInfoLength = 4;

function containsUserInfo(password: string, { email, displayName }: PasswordOwner): boolean {
  const lowered = password.toLowerCase();
  return [email.split('@')[0] ?? '', ...displayName.split(' ')]
    .filter((part) => part.length >= minUserInfoLength)
    .some((part) => lowered.includes(part.toLowerCase()));
}

/** Guidance while typing. The API applies the same rules and has the final word. */
export function checkPassword(password: string, owner: PasswordOwner): PasswordRule[] {
  const results: [string, boolean][] = [
    ['MIN_LENGTH', password.length >= owner.minLength],
    ['REQUIRES_UPPER', /\p{Lu}/u.test(password)],
    ['REQUIRES_LOWER', /\p{Ll}/u.test(password)],
    ['REQUIRES_DIGIT', /\p{Nd}/u.test(password)],
    ['REQUIRES_SYMBOL', /[^\p{L}\p{Nd}]/u.test(password)],
    ['CONTAINS_USER_INFO', password !== '' && !containsUserInfo(password, owner)],
  ];
  return results.map(([code, isMet]) => ({
    code,
    isMet,
    label: passwordRuleLabels(code, owner.minLength),
  }));
}
