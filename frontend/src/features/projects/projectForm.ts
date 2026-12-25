import type { Project, ProjectInput } from '@/features/projects/projectsApi';

export interface FieldsProps {
  values: ProjectInput;
  change: (patch: Partial<ProjectInput>) => void;
}

const NEW_PROJECT: ProjectInput = {
  name: '',
  code: '',
  type: 'Internal',
  description: null,
  startDate: null,
  endDate: null,
  estimatedHours: null,
  ownerId: null,
};

const inputOf = (project: Project): ProjectInput => ({
  name: project.name,
  code: project.code,
  type: project.type,
  description: project.description,
  startDate: project.startDate,
  endDate: project.endDate,
  estimatedHours: project.estimatedHours,
  ownerId: null,
});

export const initialProject = (project: Project | null): ProjectInput =>
  project === null ? { ...NEW_PROJECT } : inputOf(project);

export const isValidProject = (values: ProjectInput): boolean =>
  values.name.trim().length >= 3 &&
  /^[A-Z0-9]{2,10}$/.test(values.code) &&
  values.startDate !== null &&
  (values.endDate === null || values.endDate >= values.startDate);
