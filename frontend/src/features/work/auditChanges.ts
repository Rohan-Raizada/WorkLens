const MAX_LENGTH = 200;

/** A stored snapshot as "field: value" pairs, leaving out identifiers and empty values. */
export function describeChanges(json: string | null): string {
  if (json === null) return '';
  let values: unknown;
  try {
    values = JSON.parse(json);
  } catch {
    return json.slice(0, MAX_LENGTH);
  }
  if (typeof values !== 'object' || values === null) return json.slice(0, MAX_LENGTH);
  const text = Object.entries(values)
    .filter(([key, value]) => value !== null && !/(^id|Id)$/.test(key))
    .map(([key, value]) => `${key}: ${typeof value === 'string' ? value : JSON.stringify(value)}`)
    .join(', ');
  return text.length > MAX_LENGTH ? `${text.slice(0, MAX_LENGTH)}…` : text;
}
