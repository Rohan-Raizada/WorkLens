import type { Option } from './data';

export interface Task {
  id: string;
  key: string;
  projectId: string;
  projectName: string;
  title: string;
  description: string | null;
  priority: string;
  status: string;
  estimateHours: number | null;
  actualHours: number;
  dueDate: string | null;
  assigneeId: string | null;
  assigneeName: string | null;
  allowedStatuses: string[];
  comments: { author: string; text: string; atUtc: string }[];
  logs?: { workDate: string; person: string; minutes: number; note: string | null }[];
  history?: { atUtc: string; actor: string; change: string }[];
}

export const statusLabel = (status: string): string => status.replace('_', ' ');

export const choices = (values: string[]): Option[] =>
  values.map((value) => ({ value, label: statusLabel(value) }));

export const statuses = ['TODO', 'IN_PROGRESS', 'BLOCKED', 'IN_REVIEW', 'COMPLETED', 'CANCELLED'];
