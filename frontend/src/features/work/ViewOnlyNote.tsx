import { Alert } from '@mui/material';
import { useTracksWork } from './useTracksWork';

export function ViewOnlyNote(): React.JSX.Element | null {
  if (useTracksWork()) return null;
  return (
    <Alert severity="info">
      View only. HR and system administrators do not log time or submit timesheets.
    </Alert>
  );
}
