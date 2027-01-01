import { useEffect, useState } from 'react';
import { flushSync } from 'react-dom';

/** True while the browser is printing, so that paged tables can show every row. */
export function usePrinting(): boolean {
  const [isPrinting, setIsPrinting] = useState(false);
  useEffect(() => {
    const start = (): void => {
      flushSync(() => {
        setIsPrinting(true);
      });
    };
    const stop = (): void => {
      setIsPrinting(false);
    };
    window.addEventListener('beforeprint', start);
    window.addEventListener('afterprint', stop);
    return () => {
      window.removeEventListener('beforeprint', start);
      window.removeEventListener('afterprint', stop);
    };
  }, []);
  return isPrinting;
}
