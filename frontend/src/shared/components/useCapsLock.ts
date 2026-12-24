import { useState, type KeyboardEvent } from 'react';

interface CapsLock {
  isOn: boolean;
  watch: (event: KeyboardEvent) => void;
}

export function useCapsLock(): CapsLock {
  const [isOn, setIsOn] = useState(false);
  const watch = (event: KeyboardEvent): void => {
    setIsOn(event.getModifierState('CapsLock'));
  };
  return { isOn, watch };
}
