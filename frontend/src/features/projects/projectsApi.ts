import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';
import type { ProjectMessages } from '@/shared/constants/projectMessages';

export const PROJECT_PAGE_SIZE = 25;

export type ProjectType = keyof typeof ProjectMessages.types;
export type ProjectStatus = keyof typeof ProjectMessages.statuses;

export interface ProjectSummary {
  id: string;
  code: string;
  name: string;
  type: ProjectType;
  status: ProjectStatus;
  ownerName: string;
  memberCount: number;
  estimatedHours: number | null;
}

export interface Project extends Omit<ProjectSummary, 'memberCount'> {
  description: string | null;
  ownerId: string;
  startDate: string;
  endDate: string | null;
  canEdit: boolean;
  canManageMembers: boolean;
  version: string;
}

export interface ProjectInput {
  name: string;
  code: string;
  type: ProjectType;
  description: string | null;
  startDate: string | null;
  endDate: string | null;
  estimatedHours: number | null;
  ownerId: string | null;
}

export interface Member {
  employeeId: string;
  name: string;
  isOwner: boolean;
  joinedOn: string;
}

export interface Person {
  id: string;
  name: string;
  canOwn: boolean;
}

const projectPath = (id: string): string => `${ApiRoutes.Projects}/${encodeURIComponent(id)}`;

export const listProjects = (
  page: number,
  search: string,
): Promise<{ items: ProjectSummary[]; totalCount: number }> => {
  const query = `page=${page.toString()}&pageSize=${PROJECT_PAGE_SIZE.toString()}`;
  return apiRequest(`${ApiRoutes.Projects}?${query}&q=${encodeURIComponent(search)}`);
};

export const getProject = (id: string): Promise<Project> => apiRequest(projectPath(id));

export const saveProject = (project: Project | null, input: ProjectInput): Promise<Project> =>
  project === null
    ? apiRequest(ApiRoutes.Projects, { method: 'POST', body: input })
    : apiRequest(projectPath(project.id), {
        method: 'PUT',
        body: input,
        ifMatch: project.version,
      });

export const listMembers = (id: string): Promise<Member[]> =>
  apiRequest(`${projectPath(id)}/members`);

export const listPeople = (): Promise<Person[]> => apiRequest(`${ApiRoutes.Projects}/people`);

export const addMembers = (id: string, employeeIds: string[]): Promise<void> =>
  apiRequest(`${projectPath(id)}/members`, { method: 'POST', body: { employeeIds } });

export const removeMember = (id: string, employeeId: string): Promise<void> =>
  apiRequest(`${projectPath(id)}/members/${encodeURIComponent(employeeId)}`, { method: 'DELETE' });

export const makeOwner = (id: string, ownerId: string): Promise<void> =>
  apiRequest(`${projectPath(id)}/owner`, { method: 'PUT', body: { ownerId } });
