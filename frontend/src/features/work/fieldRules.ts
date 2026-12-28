import type { Field } from './Input';

const textProblem = ({ minLength = 0 }: Field, value: string): string | null =>
  value.trim().length < minLength ? `Enter at least ${String(minLength)} characters.` : null;

function numberProblem({ min = 0, max, whole }: Field, value: string): string | null {
  const number = Number(value);
  if (whole === true && !Number.isInteger(number)) return 'Enter a whole number.';
  if (number < min) return `Must be at least ${String(min)}.`;
  return max !== undefined && number > max ? `Must be at most ${String(max)}.` : null;
}

/** Dates are written year first, so they compare as text. */
function orderProblem(field: Field, values: Record<string, string>): string | null {
  const earlier = values[field.notBefore ?? ''] ?? '';
  const value = values[field.name] ?? '';
  return earlier !== '' && value < earlier ? 'Cannot be before the start.' : null;
}

/** What is wrong with a filled field, or nothing. */
export function problemOf(field: Field, values: Record<string, string>): string | null {
  const value = values[field.name] ?? '';
  if (value === '') return null;
  if (field.type === 'number') return numberProblem(field, value);
  return textProblem(field, value) ?? orderProblem(field, values);
}
