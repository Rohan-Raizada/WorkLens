/**
 * Remembers a sign-out the server has not confirmed. The refresh cookie cannot be removed from
 * script, so until the server answers, the next load must not restore the session.
 * This is a flag only; no token is ever stored.
 */
const key = 'worklens.signOutPending';

export const signOutMarker = {
  set: (): void => {
    localStorage.setItem(key, 'true');
  },
  clear: (): void => {
    localStorage.removeItem(key);
  },
  isSet: (): boolean => localStorage.getItem(key) !== null,
};
