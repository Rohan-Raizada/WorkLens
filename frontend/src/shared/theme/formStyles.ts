import type { Components, Theme } from '@mui/material/styles';

const ring = (colour: string): string => `0 0 0 4px color-mix(in srgb, ${colour} 16%, transparent)`;

const inputs: Components<Theme> = {
  MuiOutlinedInput: {
    styleOverrides: {
      root: ({ theme }) => ({
        borderRadius: 10,
        backgroundColor: theme.vars?.palette.background.paper,
        transition: 'box-shadow 150ms',
        '&:hover:not(.Mui-disabled):not(.Mui-error) .MuiOutlinedInput-notchedOutline': {
          borderColor: theme.vars?.palette.primary.main,
        },
        '&.Mui-focused': { boxShadow: ring(theme.vars?.palette.primary.main ?? '') },
        '&.Mui-focused.Mui-error': { boxShadow: ring(theme.vars?.palette.error.main ?? '') },
        '&.Mui-disabled': { backgroundColor: theme.vars?.palette.action.hover },
        '& .MuiInputAdornment-root': { color: theme.vars?.palette.text.secondary },
      }),
    },
  },
  MuiFormHelperText: { styleOverrides: { root: { marginLeft: 4 } } },
};

const dialogs: Components<Theme> = {
  MuiDialog: { styleOverrides: { paper: { borderRadius: 16 } } },
  MuiDialogTitle: {
    styleOverrides: {
      root: ({ theme }) => ({
        padding: '20px 24px',
        fontWeight: 700,
        borderBottom: `1px solid ${theme.vars?.palette.divider ?? ''}`,
      }),
    },
  },
  // The extra top space keeps the first field's floating label from being cut off.
  MuiDialogContent: {
    styleOverrides: { root: { padding: 24, '.MuiDialogTitle-root + &': { paddingTop: 20 } } },
  },
  MuiDialogActions: {
    styleOverrides: {
      root: ({ theme }) => ({
        padding: '16px 24px',
        gap: 4,
        borderTop: `1px solid ${theme.vars?.palette.divider ?? ''}`,
        backgroundColor: theme.vars?.palette.action.hover,
      }),
    },
  },
};

/** How every form field and dialog looks, so no screen styles its own. */
export const formComponents: Components<Theme> = { ...inputs, ...dialogs };
