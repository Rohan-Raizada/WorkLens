import '@testing-library/jest-dom/vitest';
import { configure } from '@testing-library/react';

// A screen's code is loaded on first use, which can take over a second on a busy machine.
configure({ asyncUtilTimeout: 15000 });

afterEach(() => {
  localStorage.clear();
});
