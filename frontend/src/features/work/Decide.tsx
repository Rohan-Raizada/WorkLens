import { ActionMenu } from './ActionMenu';

const reason = [{ name: 'comment', maxLength: 500, label: 'Reason', required: true } as const];

/** Approve at once, or reject with a reason. */
export function Decide({ path }: { path: string }): React.JSX.Element {
  return (
    <ActionMenu
      actions={[
        {
          label: 'Approve',
          tone: 'success.main',
          call: { path, method: 'POST', body: { approve: true } },
        },
        {
          label: 'Reject',
          tone: 'error.main',
          fields: reason,
          ask: (values) => ({
            path,
            method: 'POST',
            body: { approve: false, comment: values['comment'] },
          }),
        },
      ]}
    />
  );
}
