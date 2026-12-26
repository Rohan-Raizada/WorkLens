import { ActButton, AskButton } from './kit';

/** Approve at once, or reject with a reason. */
export function Decide({ path }: { path: string }): React.JSX.Element {
  return (
    <>
      <ActButton label="Approve" call={{ path, method: 'POST', body: { approve: true } }} />
      <AskButton
        label="Reject"
        fields={[{ name: 'comment', label: 'Reason', required: true }]}
        call={(values) => ({
          path,
          method: 'POST',
          body: { approve: false, comment: values['comment'] },
        })}
      />
    </>
  );
}
