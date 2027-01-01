import { AppRoutes } from '@/shared/constants/appRoutes';

describe('AppRoutes', () => {
  it('has unique paths so two screens never share a route', () => {
    const paths = Object.values(AppRoutes);

    expect(new Set(paths).size).toBe(paths.length);
  });

  it('starts every path with a slash', () => {
    for (const path of Object.values(AppRoutes)) {
      expect(path.startsWith('/')).toBe(true);
    }
  });
});
