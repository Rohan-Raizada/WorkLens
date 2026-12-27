import { Alert, Button, Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { FeatureSwitches } from '@/features/settings/FeatureSwitches';
import { listSettings, type Setting } from '@/features/settings/settingsApi';
import { SettingsGroups } from '@/features/settings/SettingsGroups';
import { useSettingsForm, type SettingsForm } from '@/features/settings/useSettingsForm';
import { errorCodeOf } from '@/shared/api/ApiError';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { errorMessageFor } from '@/shared/constants/messages';
import { SettingMessages } from '@/shared/constants/settingMessages';

function Heading({ form }: { form: SettingsForm }): React.JSX.Element {
  return (
    <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
      <Typography variant="h4" component="h1" sx={{ flexGrow: 1 }}>
        {SettingMessages.title}
      </Typography>
      <Button disabled={!form.isDirty} onClick={form.discard}>
        {SettingMessages.discard}
      </Button>
      <Button
        variant="contained"
        disabled={!form.canSave}
        loading={form.save.isPending}
        onClick={() => {
          form.save.mutate();
        }}
      >
        {SettingMessages.save}
      </Button>
    </Stack>
  );
}

function Outcome({ form }: { form: SettingsForm }): React.JSX.Element {
  return (
    <>
      {form.isTooWeak && <Alert severity="error">{SettingMessages.tooFewKinds}</Alert>}
      {form.save.isSuccess && <Alert severity="success">{SettingMessages.saved}</Alert>}
      {form.save.isError && (
        <Alert severity="error">{errorMessageFor(errorCodeOf(form.save.error))}</Alert>
      )}
    </>
  );
}

function SettingsEditor({ saved }: { saved: Setting[] }): React.JSX.Element {
  const form = useSettingsForm(saved);
  return (
    <Stack spacing={3}>
      <Heading form={form} />
      <Outcome form={form} />
      <SettingsGroups values={form.values} errors={form.errors} onChange={form.change} />
      <FeatureSwitches />
    </Stack>
  );
}

export function SettingsPage(): React.JSX.Element {
  const settings = useQuery({ queryKey: ['settings'], queryFn: listSettings });
  if (settings.isError) return <LoadFailed onRetry={() => void settings.refetch()} />;
  if (settings.data === undefined) return <FullPageSpinner />;
  return <SettingsEditor saved={settings.data} />;
}
