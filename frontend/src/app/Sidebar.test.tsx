import { screen, within } from '@testing-library/react';
import { aUser, fakeApi, renderAppAt, sessionOf } from '@/test/fakeApi';

describe('collapsed sidebar', () => {
  it('keeps the logo and drops the name', async () => {
    fakeApi(sessionOf(aUser()));
    const { user } = renderAppAt('/');
    const navigation = await screen.findByRole('navigation', { name: 'Main' });
    expect(within(navigation).getByText('WorkLens')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Collapse or expand the sidebar' }));

    expect(within(navigation).getByRole('img', { name: 'WorkLens' })).toBeInTheDocument();
    expect(within(navigation).queryByText('WorkLens')).not.toBeInTheDocument();
  });

  it('separates the groups with lines instead of hidden headings, and keeps link names', async () => {
    fakeApi(sessionOf(aUser({ permissions: ['roles.manage'] })));
    const { user } = renderAppAt('/');
    const navigation = await screen.findByRole('navigation', { name: 'Main' });

    await user.click(screen.getByRole('button', { name: 'Collapse or expand the sidebar' }));

    expect(within(navigation).queryByText('Admin')).not.toBeInTheDocument();
    expect(within(navigation).getByRole('separator')).toBeInTheDocument();
    expect(within(navigation).getByRole('link', { name: 'Roles' })).toBeInTheDocument();
  });
});
