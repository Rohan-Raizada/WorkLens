import { Messages } from '@/shared/constants/messages';

const noon = 12;
const evening = 17;

export function greetingFor(now: Date): string {
  const hour = now.getHours();
  if (hour < noon) return Messages.goodMorning;
  return hour < evening ? Messages.goodAfternoon : Messages.goodEvening;
}
