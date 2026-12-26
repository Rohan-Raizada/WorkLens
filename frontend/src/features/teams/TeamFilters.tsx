import { FormControlLabel, Stack, Switch, TextField } from '@mui/material';
import { TeamMessages } from '@/shared/constants/teamMessages';

export interface TeamFilter {
  search: string;
  showInactive: boolean;
}

export function TeamFilters(props: {
  filter: TeamFilter;
  onChange: (filter: TeamFilter) => void;
}): React.JSX.Element {
  const { filter, onChange } = props;
  return (
    <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
      <TextField
        size="small"
        label={TeamMessages.search}
        value={filter.search}
        onChange={(event) => {
          onChange({ ...filter, search: event.target.value });
        }}
      />
      <FormControlLabel
        label={TeamMessages.showInactive}
        control={
          <Switch
            checked={filter.showInactive}
            onChange={(event) => {
              onChange({ ...filter, showInactive: event.target.checked });
            }}
          />
        }
      />
    </Stack>
  );
}
