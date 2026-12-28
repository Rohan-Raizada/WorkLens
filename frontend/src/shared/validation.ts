const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/;
const PERSON_NAME = /^[\p{L}\p{M}][\p{L}\p{M} .'’-]*$/u;
/** The international form the server stores. */
const PHONE = /^\+[1-9][0-9]{6,14}$/;

/** Each returns what is wrong with a filled value, or nothing. An empty value is left to "required". */
const check =
  (pattern: RegExp, message: string) =>
  (value: string): string | null =>
    value.trim() === '' || pattern.test(value.trim()) ? null : message;

export const emailProblem = check(EMAIL, 'Enter a valid email address.');
export const nameProblem = check(PERSON_NAME, 'Use letters, spaces, dots, apostrophes or hyphens.');
export const phoneProblem = check(PHONE, 'Use the international form, e.g. +919812345678.');
