import { render, screen } from '@testing-library/react';
import { App } from '@/app/App';

describe('App', () => {
  it('shows the application name as the main heading', () => {
    render(<App />);

    expect(screen.getByRole('heading', { level: 1, name: 'WorkLens' })).toBeInTheDocument();
  });
});
