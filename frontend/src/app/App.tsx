import { BrowserRouter } from 'react-router';
import { AppRoot } from '@/app/AppRoot';

export function App(): React.JSX.Element {
  return (
    <BrowserRouter>
      <AppRoot />
    </BrowserRouter>
  );
}
