import { useEffect, useState } from 'react';

interface Countdown {
  secondsLeft: number;
  start: (seconds: number) => void;
}

export function useCountdown(): Countdown {
  const [secondsLeft, setSecondsLeft] = useState(0);
  useEffect(() => {
    if (secondsLeft <= 0) return undefined;
    const timer = setTimeout(() => {
      setSecondsLeft(secondsLeft - 1);
    }, 1000);
    return () => {
      clearTimeout(timer);
    };
  }, [secondsLeft]);
  return { secondsLeft, start: setSecondsLeft };
}
