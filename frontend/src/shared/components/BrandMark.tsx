import { Box } from '@mui/material';

/** An original lens-over-bars mark: work, seen clearly. */
export function BrandMark({ size = 36 }: { size?: number }): React.JSX.Element {
  return (
    <Box component="svg" viewBox="0 0 32 32" aria-hidden sx={{ width: size, height: size }}>
      <rect width="32" height="32" rx="9" fill="#4f46e5" />
      <circle cx="14" cy="14" r="7.5" fill="none" stroke="#fff" strokeWidth="2.4" />
      <path d="M11 16.5v-3M14 16.5v-6M17 16.5v-4.5" stroke="#fff" strokeWidth="1.8" />
      <path d="M19.8 19.8 25 25" stroke="#5eead4" strokeWidth="3" strokeLinecap="round" />
    </Box>
  );
}
