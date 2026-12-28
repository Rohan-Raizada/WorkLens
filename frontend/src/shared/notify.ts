export interface Notice {
  severity: 'success' | 'error';
  text: string;
}

type Listener = (notice: Notice) => void;

const listeners = new Set<Listener>();

/** Shows a short message at the bottom of the screen, from anywhere. */
export const notify = (notice: Notice): void => {
  listeners.forEach((listener) => {
    listener(notice);
  });
};

export const onNotice = (listener: Listener): (() => void) => {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
};
