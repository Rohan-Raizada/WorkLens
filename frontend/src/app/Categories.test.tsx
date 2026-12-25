import { screen, within } from '@testing-library/react';
import { aUser, fakeApi, renderAppAt, sessionOf, type FakeRoutes } from '@/test/fakeApi';

const admin = aUser({ permissions: ['categories.manage'] });

const category = {
  id: 'c1',
  code: 'DEVELOPMENT',
  name: 'Development',
  description: null,
  sortOrder: 1,
  isActive: true,
  version: 'v1',
};

const api = (routes: FakeRoutes = {}): string[] =>
  fakeApi({
    ...sessionOf(admin),
    'GET /api/v1/categories': { status: 200, body: [category] },
    ...routes,
  });

describe('work categories', () => {
  it('lists categories with their codes', async () => {
    api();
    renderAppAt('/admin/categories');

    const row = await screen.findByRole('row', { name: /DEVELOPMENT/ });
    expect(within(row).getByText('Development')).toBeInTheDocument();
  });

  it('refuses the screen without categories.manage', async () => {
    fakeApi(sessionOf(aUser({ permissions: ['employees.view'] })));
    renderAppAt('/admin/categories');

    expect(await screen.findByRole('heading', { name: 'Access denied' })).toBeInTheDocument();
  });

  it('creates a category', async () => {
    const calls = api({ 'POST /api/v1/categories': { status: 201, body: category } });
    const { user } = renderAppAt('/admin/categories');

    await user.click(await screen.findByRole('button', { name: 'New category' }));
    const dialog = screen.getByRole('dialog');
    await user.type(within(dialog).getByLabelText(/^code/i), 'TESTING');
    await user.type(within(dialog).getByLabelText(/^name/i), 'Testing');
    await user.click(within(dialog).getByRole('button', { name: 'Save' }));

    expect(calls).toContain('POST /api/v1/categories');
  });

  it('CFG-S18: keeps the code fixed when editing and does not send it', async () => {
    api({ 'PUT /api/v1/categories/c1': { status: 200, body: category } });
    const sent = vi.spyOn(globalThis, 'fetch');
    const { user } = renderAppAt('/admin/categories');

    await user.click(await screen.findByRole('button', { name: 'Edit Development' }));
    const dialog = screen.getByRole('dialog');
    expect(within(dialog).getByLabelText(/^code/i)).toBeDisabled();
    await user.click(within(dialog).getByRole('button', { name: 'Save' }));

    const update = sent.mock.calls.find(([, init]) => init?.method === 'PUT');
    expect(update?.[1]?.body).not.toContain('DEVELOPMENT');
  });

  it('asks before deactivating a category', async () => {
    const calls = api({
      'POST /api/v1/categories/c1/deactivate': { status: 200, body: category },
    });
    const { user } = renderAppAt('/admin/categories');

    await user.click(await screen.findByRole('button', { name: 'Deactivate Development' }));
    expect(calls).not.toContain('POST /api/v1/categories/c1/deactivate');
    await user.click(
      within(screen.getByRole('dialog')).getByRole('button', { name: 'Deactivate' }),
    );

    expect(calls).toContain('POST /api/v1/categories/c1/deactivate');
  });
});
