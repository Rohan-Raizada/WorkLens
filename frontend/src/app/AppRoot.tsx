import { CssBaseline } from '@mui/material';
import { ThemeProvider } from '@mui/material/styles';
import { AppRouter } from '@/app/AppRouter';
import { AuthProvider } from '@/features/auth/AuthProvider';
import { theme } from '@/shared/theme/theme';

/** Everything inside the router, so tests can supply an in-memory one. */
export function AppRoot(): React.JSX.Element {
  return (
    <ThemeProvider theme={theme}>
      <CssBaseline />
      <AuthProvider>
        <AppRouter />
      </AuthProvider>
    </ThemeProvider>
  );
}
