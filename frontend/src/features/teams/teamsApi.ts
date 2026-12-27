import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';

export interface Team {
  id: string;
  name: string;
  description: string | null;
  leadId: string | null;
  leadName: string | null;
  isActive: boolean;
  memberCount: number;
  version: string;
}

export interface TeamInput {
  name: string;
  description: string | null;
  leadId: string | null;
  isActive: boolean;
}

export interface TeamMember {
  id: string;
  displayName: string;
  email: string;
  joiningDate: string;
  role: string;
}

export interface TeamCandidate {
  id: string;
  displayName: string;
  teamIds: string[];
  canLead: boolean;
}

const teamPath = (id: string): string => `${ApiRoutes.Teams}/${encodeURIComponent(id)}`;

export const listTeams = (): Promise<Team[]> =>
  apiRequest(`${ApiRoutes.Teams}?includeInactive=true`);

export const getTeam = (id: string): Promise<Team> => apiRequest(teamPath(id));

export const saveTeam = (team: Team | null, input: TeamInput): Promise<Team> =>
  team === null
    ? apiRequest(ApiRoutes.Teams, { method: 'POST', body: input })
    : apiRequest(teamPath(team.id), { method: 'PUT', body: input, ifMatch: team.version });

export const listMembers = (teamId: string): Promise<TeamMember[]> =>
  apiRequest(`${teamPath(teamId)}/members`);

export const listCandidates = (): Promise<TeamCandidate[]> =>
  apiRequest(`${ApiRoutes.Teams}/candidates`);

export const addMembers = (teamId: string, employeeIds: string[]): Promise<unknown> =>
  apiRequest(`${teamPath(teamId)}/members`, { method: 'POST', body: { employeeIds } });

export const removeMember = (teamId: string, employeeId: string): Promise<void> =>
  apiRequest(`${teamPath(teamId)}/members/${encodeURIComponent(employeeId)}`, {
    method: 'DELETE',
  });
