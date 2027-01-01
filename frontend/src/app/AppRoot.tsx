import { CssBaseline } from '@mui/material';
import { ThemeProvider } from '@mui/material/styles';
import { QueryClientProvider } from '@tanstack/react-query';
import { useState } from 'react';
import { AppRouter } from '@/app/AppRouter';
import { createQueryClient } from '@/app/queryClient';
import { AuthProvider } from '@/features/auth/AuthProvider';
import { Toaster } from '@/shared/components/Toaster';
import { theme } from '@/shared/theme/theme';

/** Everything inside the router, so tests can supply an in-memory one. */
export function AppRoot(): React.JSX.Element {
  const [queries] = useState(createQueryClient);
  return (
    <ThemeProvider theme={theme}>
      <CssBaseline />
      <QueryClientProvider client={queries}>
        <AuthProvider>
          <AppRouter />
          <Toaster />
        </AuthProvider>
      </QueryClientProvider>
    </ThemeProvider>
  );
}
