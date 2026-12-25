import { screen, within } from '@testing-library/react';
import { aUser, fakeApi, renderAppAt, sessionOf, type FakeRoutes } from '@/test/fakeApi';

const admin = aUser({ permissions: ['offices.manage'] });

const office = {
  id: 'o1',
  code: 'PUNE',
  name: 'Pune',
  timeZoneId: 'Asia/Kolkata',
  isActive: true,
  staffCount: 3,
  version: 'v1',
};

const api = (routes: FakeRoutes = {}): string[] =>
  fakeApi({
    ...sessionOf(admin),
    'GET /api/v1/offices': { status: 200, body: [office] },
    ...routes,
  });

describe('offices', () => {
  it('lists offices with their time zone and head count', async () => {
    api();
    renderAppAt('/admin/offices');

    const row = await screen.findByRole('row', { name: /PUNE/ });
    expect(within(row).getByText('Asia/Kolkata')).toBeInTheDocument();
    expect(within(row).getByText('3')).toBeInTheDocument();
  });

  it('refuses the screen without offices.manage', async () => {
    fakeApi(sessionOf(aUser({ permissions: ['employees.view'] })));
    renderAppAt('/admin/offices');

    expect(await screen.findByRole('heading', { name: 'Access denied' })).toBeInTheDocument();
  });

  it('creates an office', async () => {
    const calls = api({ 'POST /api/v1/offices': { status: 201, body: office } });
    const { user } = renderAppAt('/admin/offices');

    await user.click(await screen.findByRole('button', { name: 'New office' }));
    const dialog = screen.getByRole('dialog');
    await user.type(within(dialog).getByLabelText(/^code/i), 'NOIDA');
    await user.type(within(dialog).getByLabelText(/^name/i), 'Noida');
    await user.click(within(dialog).getByRole('button', { name: 'Save' }));

    expect(calls).toContain('POST /api/v1/offices');
  });

  it('locks the time zone of an office that has people', async () => {
    api();
    const { user } = renderAppAt('/admin/offices');

    await user.click(await screen.findByRole('button', { name: 'Edit Pune' }));

    expect(screen.getByLabelText(/^time zone/i)).toBeDisabled();
    expect(screen.getByLabelText(/^code/i)).toBeDisabled();
  });

  it('says why an office in use cannot be deactivated', async () => {
    api({
      'POST /api/v1/offices/o1/deactivate': { status: 409, body: { errorCode: 'OFFICE_IN_USE' } },
    });
    const { user } = renderAppAt('/admin/offices');

    await user.click(await screen.findByRole('button', { name: 'Deactivate Pune' }));
    await user.click(
      within(screen.getByRole('dialog')).getByRole('button', { name: 'Deactivate' }),
    );

    expect(await screen.findByText(/move its employees/i)).toBeInTheDocument();
  });
});
