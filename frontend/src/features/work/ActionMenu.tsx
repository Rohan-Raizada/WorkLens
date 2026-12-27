import { Alert } from '@mui/material';
import { useState } from 'react';
import { errorCodeOf } from '@/shared/api/ApiError';
import { RowMenu, type RowChoice } from '@/shared/components/RowMenu';
import { errorMessageFor } from '@/shared/constants/messages';
import { useAct, type Call } from './data';
import type { Field } from './Input';
import type { Values } from './kit';
import { EntityDialog } from './kit';

/** One entry: it calls at once, asks for details first, opens something or just runs. */
export type Action = Pick<RowChoice, 'label' | 'tone'> &
  (
    | { call: Call }
    | { fields: Field[]; ask: (values: Values) => Call }
    | { open: (close: () => void) => React.ReactNode }
    | { run: () => void }
  );

function Opened({ action, onClose }: { action: Action; onClose: () => void }): React.ReactNode {
  if ('open' in action) return action.open(onClose);
  if (!('ask' in action)) return null;
  return (
    <EntityDialog title={action.label} fields={action.fields} call={action.ask} onClose={onClose} />
  );
}

const choicesOf = (
  actions: Action[],
  send: (call: Call) => void,
  show: (action: Action) => void,
): RowChoice[] =>
  actions.map((action) => ({
    label: action.label,
    ...(action.tone === undefined ? {} : { tone: action.tone }),
    onClick: (): void => {
      if ('call' in action) send(action.call);
      else if ('run' in action) action.run();
      else show(action);
    },
  }));

/** The three-dot menu of a row whose actions talk to the server. */
export function ActionMenu(props: { actions: Action[]; name?: string }): React.JSX.Element {
  const act = useAct();
  const [opened, setOpened] = useState<Action | null>(null);
  const choices = choicesOf(props.actions, act.mutate, setOpened);
  return (
    <>
      <RowMenu
        choices={choices}
        isBusy={act.isPending}
        {...(props.name === undefined ? {} : { name: props.name })}
      />
      {act.error !== null && (
        <Alert severity="error">{errorMessageFor(errorCodeOf(act.error))}</Alert>
      )}
      {opened !== null && (
        <Opened
          action={opened}
          onClose={() => {
            setOpened(null);
          }}
        />
      )}
    </>
  );
}
