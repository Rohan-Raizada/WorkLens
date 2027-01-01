import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';
import type { ProjectMessages } from '@/shared/constants/projectMessages';

export const PROJECT_PAGE_SIZE = 10;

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
  allowedStatuses: ProjectStatus[];
  canUnarchive: boolean;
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
  role: string;
}

export interface Person {
  id: string;
  name: string;
  canOwn: boolean;
}

const projectPath = (id: string): string => `${ApiRoutes.Projects}/${encodeURIComponent(id)}`;

export interface ProjectFilter {
  page: number;
  search: string;
  showArchived: boolean;
}

export const listProjects = (
  filter: ProjectFilter,
): Promise<{ items: ProjectSummary[]; totalCount: number }> => {
  const query = `page=${filter.page.toString()}&pageSize=${PROJECT_PAGE_SIZE.toString()}`;
  const archived = filter.showArchived ? '&showArchived=true' : '';
  const search = encodeURIComponent(filter.search);
  return apiRequest(`${ApiRoutes.Projects}?${query}&q=${search}${archived}`);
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

export interface HistoryEntry {
  fromStatus: ProjectStatus;
  toStatus: ProjectStatus;
  changedByName: string;
  changedUtc: string;
  reason: string | null;
}

export const listHistory = (id: string): Promise<HistoryEntry[]> =>
  apiRequest(`${projectPath(id)}/status-history`);

export const changeStatus = (
  project: Project,
  toStatus: ProjectStatus,
  reason: string,
): Promise<void> =>
  apiRequest(`${projectPath(project.id)}/status`, {
    method: 'POST',
    body: { toStatus, reason: reason.trim() || null },
    ifMatch: project.version,
  });

export const unarchiveProject = (project: Project): Promise<void> =>
  apiRequest(`${projectPath(project.id)}/unarchive`, { method: 'POST', ifMatch: project.version });
