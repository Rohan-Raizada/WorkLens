import { Button, GlobalStyles } from '@mui/material';

// Only the page content is printed: no menu, header, buttons or filters.
const printStyles = {
  '@media print': {
    'nav, header, button, form, .MuiDrawer-root, .no-print': { display: 'none !important' },
    body: { backgroundColor: '#fff' },
    '.MuiTableContainer-root': { overflow: 'visible' },
  },
};

/** Opens the print dialog, where "Save as PDF" writes the file. */
export function PdfButton(): React.JSX.Element {
  return (
    <>
      <GlobalStyles styles={printStyles} />
      <Button
        variant="outlined"
        onClick={() => {
          window.print();
        }}
      >
        Save as PDF
      </Button>
    </>
  );
}
