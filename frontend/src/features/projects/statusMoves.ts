import type { Project, ProjectStatus } from '@/features/projects/projectsApi';
import { ProjectMessages } from '@/shared/constants/projectMessages';

export const isReopening = (project: Project, to: ProjectStatus): boolean =>
  project.status === 'Completed' && to === 'Active';

/** What the move is called depends on where the project is coming from. */
export const moveLabel = (project: Project, to: ProjectStatus): string => {
  if (isReopening(project, to)) return ProjectMessages.reopen;
  if (project.status === 'OnHold' && to === 'Active') return ProjectMessages.resume;
  return ProjectMessages.moves[to];
};
