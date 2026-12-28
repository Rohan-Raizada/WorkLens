import { useState } from 'react';
import { useLookup, type Call, type Option } from './data';
import type { Field } from './Input';
import { EntityDialog, toBody, type Values } from './kit';
import { choices, type Task } from './tasks';

const priorities = choices(['LOW', 'MEDIUM', 'HIGH', 'CRITICAL']);

function fieldsFor(isNew: boolean, projects: Option[], members: Option[]): Field[] {
  const project: Field = {
    name: 'projectId',
    label: 'Project',
    type: 'select',
    options: projects,
    required: true,
  };
  return [
    ...(isNew ? [project] : []),
    { name: 'title', minLength: 3, maxLength: 200, label: 'Title', required: true },
    { name: 'description', maxLength: 5000, label: 'Description', type: 'multiline' },
    { name: 'priority', label: 'Priority', type: 'select', options: priorities },
    { name: 'assigneeId', label: 'Assignee', type: 'select', options: members },
    { name: 'estimateHours', min: 0.25, max: 1000, label: 'Estimate (hours)', type: 'number' },
    { name: 'dueDate', label: 'Due date', type: 'date' },
  ];
}

const valuesOf = (task: Task): Values => ({
  title: task.title,
  description: task.description ?? '',
  priority: task.priority,
  assigneeId: task.assigneeId ?? '',
  estimateHours: task.estimateHours === null ? '' : String(task.estimateHours),
  dueDate: task.dueDate ?? '',
});

const saveCall = (task: Task | undefined, values: Values): Call =>
  task
    ? { path: `/tasks/${task.id}`, method: 'PUT', body: toBody(values) }
    : { path: '/tasks', method: 'POST', body: toBody(values) };

/** Keeps the present assignee in the list, even for someone who may not choose other people. */
function withCurrent(members: Option[], task: Task | undefined): Option[] {
  const id = task?.assigneeId ?? null;
  if (id === null || members.some((member) => member.value === id)) return members;
  return [...members, { value: id, label: task?.assigneeName ?? '' }];
}

export function TaskDialog(props: { task?: Task; onClose: () => void }): React.JSX.Element {
  const { task } = props;
  const [projectId, setProjectId] = useState(task?.projectId ?? '');
  const projects = useLookup('projects');
  const members = useLookup('members', projectId, projectId !== '');
  return (
    <EntityDialog
      title={task ? `Edit ${task.key}` : 'New task'}
      fields={fieldsFor(!task, projects, withCurrent(members, task))}
      initial={task ? valuesOf(task) : { priority: 'MEDIUM' }}
      onChange={(values) => {
        setProjectId(values['projectId'] ?? projectId);
      }}
      call={(values) => saveCall(task, values)}
      onClose={props.onClose}
    />
  );
}
