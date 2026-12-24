import type { PermissionItem } from '@/features/roles/rolesApi';

/** The selected permissions that cannot work without this one. */
export function neededBy(
  code: string,
  selected: readonly string[],
  catalog: readonly PermissionItem[],
): string[] {
  return catalog
    .filter((item) => selected.includes(item.code) && item.requires.includes(code))
    .map((item) => item.code);
}

function withRequired(code: string, catalog: readonly PermissionItem[]): string[] {
  const requires = catalog.find((item) => item.code === code)?.requires ?? [];
  return [code, ...requires.flatMap((required) => withRequired(required, catalog))];
}

/** Ticking adds what the permission needs. Unticking is ignored while something relies on it. */
export function togglePermission(
  selected: readonly string[],
  code: string,
  catalog: readonly PermissionItem[],
): string[] {
  if (!selected.includes(code)) {
    return [...new Set([...selected, ...withRequired(code, catalog)])];
  }
  if (neededBy(code, selected, catalog).length > 0) return [...selected];
  return selected.filter((existing) => existing !== code);
}
