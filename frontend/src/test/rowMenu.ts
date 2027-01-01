import { screen } from '@testing-library/react';
import type { UserEvent } from '@testing-library/user-event';

/** Opens a row's three-dot menu and picks one entry. */
export async function chooseAction(user: UserEvent, row: string, choice: string): Promise<void> {
  await user.click(await screen.findByRole('button', { name: `Actions for ${row}` }));
  await user.click(screen.getByRole('menuitem', { name: choice }));
}
