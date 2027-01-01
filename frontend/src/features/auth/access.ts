export interface Requirement {
  any?: readonly string[];
  all?: readonly string[];
}

/** UI gating only. The API enforces every permission itself. */
export function isAllowed(held: readonly string[], requirement: Requirement = {}): boolean {
  const { any, all } = requirement;
  const hasAny = any === undefined || any.some((code) => held.includes(code));
  const hasAll = all === undefined || all.every((code) => held.includes(code));
  return hasAny && hasAll;
}
