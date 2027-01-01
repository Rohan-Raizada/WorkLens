import { alpha, createTheme, type Theme } from '@mui/material/styles';
import { formComponents } from '@/shared/theme/formStyles';

/** The single source of colour, type, shape and motion. Components use these tokens only. */
export const theme = createTheme({
  cssVariables: { colorSchemeSelector: 'data' },
  colorSchemes: {
    light: {
      palette: {
        primary: { main: '#4f46e5' },
        secondary: { main: '#0d9488' },
        background: { default: '#f6f7fb', paper: '#ffffff' },
      },
    },
    dark: {
      palette: {
        primary: { main: '#a5b4fc' },
        secondary: { main: '#5eead4' },
        background: { default: '#0b1020', paper: '#141a2e' },
      },
    },
  },
  shape: { borderRadius: 12 },
  typography: {
    fontFamily: '"Segoe UI Variable", "Segoe UI", system-ui, -apple-system, Roboto, sans-serif',
    h3: { fontWeight: 700, letterSpacing: '-0.02em' },
    h4: { fontWeight: 700, letterSpacing: '-0.02em' },
    h5: { fontWeight: 700, letterSpacing: '-0.01em' },
    h6: { fontWeight: 600 },
    button: { fontWeight: 600, textTransform: 'none' },
  },
  components: {
    ...formComponents,
    MuiTableCell: {
      styleOverrides: {
        root: { paddingBlock: 12 },
        head: { fontWeight: 700, whiteSpace: 'nowrap' },
      },
    },
    MuiCssBaseline: {
      styleOverrides: {
        '@media (prefers-reduced-motion: reduce)': {
          '*, *::before, *::after': {
            animationDuration: '1ms !important',
            transitionDuration: '1ms !important',
          },
        },
      },
    },
    MuiButton: {
      defaultProps: { disableElevation: true },
      styleOverrides: { sizeLarge: { paddingBlock: 12 } },
    },
    MuiPaper: { styleOverrides: { root: { backgroundImage: 'none' } } },
  },
});

/** The indigo-to-teal wash used behind the brand. Both ends keep white text readable. */
export const brandGradient = 'linear-gradient(140deg, #312e81 0%, #4f46e5 55%, #0f766e 100%)';

export const softShadow = (t: Theme): string =>
  `0 12px 32px ${alpha(t.palette.common.black, 0.08)}`;

/** The card a full-page form sits in. */
export const formCard = { p: 3, borderRadius: 3, boxShadow: softShadow } as const;
