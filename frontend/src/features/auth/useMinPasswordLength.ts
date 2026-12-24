import { useEffect, useState } from 'react';
import { getPasswordPolicy } from '@/features/auth/authApi';

const defaultMinLength = 12;

/** Read from the server; if that fails, the default is shown and the server still enforces. */
export function useMinPasswordLength(): number {
  const [minLength, setMinLength] = useState(defaultMinLength);
  useEffect(() => {
    getPasswordPolicy()
      .then((policy) => {
        setMinLength(policy.minLength);
      })
      .catch(() => {
        setMinLength(defaultMinLength);
      });
  }, []);
  return minLength;
}
