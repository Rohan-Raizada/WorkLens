import { useState } from 'react';
import { useApi, useLookup, type Call, type Option } from './data';
import type { Field } from './Input';
import { EntityDialog, toBody, type Values } from './kit';
import type { Task } from './tasks';

export interface Log {
  id: string;
  workDate: string;
  projectId: string | null;
  eventId: string | null;
  projectName: string;
  taskId: string | null;
  taskKey: string | null;
  activityTypeId: string;
  activityName: string;
  minutes: number;
  note: string | null;
  holidayReason: string | null;
}

function fieldsFor(projects: Option[], tasks: Option[], activities: Option[]): Field[] {
  return [
    { name: 'workDate', label: 'Date', type: 'date', required: true },
    { name: 'projectId', label: 'Project', type: 'select', options: projects, required: true },
    { name: 'taskId', label: 'Task', type: 'select', options: tasks },
    {
      name: 'activityTypeId',
      label: 'Activity',
      type: 'select',
      options: activities,
      required: true,
    },
    {
      name: 'minutes',
      min: 1,
      max: 1440,
      whole: true,
      label: 'Minutes',
      type: 'number',
      required: true,
    },
    { name: 'note', maxLength: 1000, label: 'Note', type: 'multiline' },
    { name: 'holidayReason', maxLength: 500, label: 'Reason (only on a holiday or weekly off)' },
  ];
}

const valuesOf = (log: Log): Values => ({
  workDate: log.workDate,
  projectId: log.projectId ?? '',
  taskId: log.taskId ?? '',
  activityTypeId: log.activityTypeId,
  minutes: String(log.minutes),
  note: log.note ?? '',
  holidayReason: log.holidayReason ?? '',
});

const saveCall = (log: Log | undefined, values: Values): Call =>
  log
    ? { path: `/worklogs/${log.id}`, method: 'PUT', body: toBody(values) }
    : { path: '/worklogs', method: 'POST', body: toBody(values) };

/** The person's own tasks in the project, plus the one already on the log being edited. */
function useOwnTasks(projectId: string, log: Log | undefined): Option[] {
  const mine = useApi<Task[]>(`/tasks?mine=true&projectId=${projectId}`, projectId !== '');
  const options = (mine.data ?? [])
    .filter((task) => task.status !== 'CANCELLED')
    .map((task) => ({ value: task.id, label: `${task.key} ${task.title}` }));
  const current = log?.projectId === projectId ? log.taskId : null;
  if (current === null || options.some((option) => option.value === current)) return options;
  return [...options, { value: current, label: log?.taskKey ?? '' }];
}

export function LogDialog(props: {
  date: string;
  log?: Log;
  preset?: Values;
  onClose: () => void;
}): React.JSX.Element {
  const { log } = props;
  const [projectId, setProjectId] = useState(log?.projectId ?? props.preset?.['projectId'] ?? '');
  const projects = useLookup('projects');
  const tasks = useOwnTasks(projectId, log);
  const activities = useLookup('activityTypes');
  return (
    <EntityDialog
      title={log ? 'Edit work log' : 'Log work'}
      fields={fieldsFor(projects, tasks, activities)}
      initial={log ? valuesOf(log) : { workDate: props.date, ...props.preset }}
      onChange={(values) => {
        setProjectId(values['projectId'] ?? '');
      }}
      call={(values) => saveCall(log, values)}
      onClose={props.onClose}
    />
  );
}
