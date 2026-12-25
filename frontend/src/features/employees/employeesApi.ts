import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';

export const PAGE_SIZE = 25;

export interface EmployeeSummary {
  id: string;
  employeeCode: string;
  displayName: string;
  email: string;
  roles: string[];
  isActive: boolean;
}

export interface EmployeePage {
  items: EmployeeSummary[];
  totalCount: number;
}

export interface RoleOption {
  id: string;
  name: string;
}

export interface NewEmployee {
  firstName: string;
  lastName: string;
  email: string;
  joiningDate: string;
  roleIds: string[];
}

export interface Credential {
  email: string;
  temporaryPassword: string;
}

export const listEmployees = (page: number): Promise<EmployeePage> =>
  apiRequest(`${ApiRoutes.Employees}?page=${page.toString()}&pageSize=${PAGE_SIZE.toString()}`);

export const listRoleOptions = (): Promise<RoleOption[]> => apiRequest(ApiRoutes.Roles);

export const createEmployee = (input: NewEmployee): Promise<Credential> =>
  apiRequest(ApiRoutes.Employees, { method: 'POST', body: input });

export const resetPassword = (id: string): Promise<Credential> =>
  apiRequest(`${ApiRoutes.Employees}/${encodeURIComponent(id)}/reset-password`, { method: 'POST' });

export interface EmployeeDetail extends EmployeeSummary {
  joiningDate: string;
  version: string;
}

export type EmployeeChanges = Pick<EmployeeDetail, 'displayName' | 'email' | 'joiningDate'>;

const employeePath = (id: string): string => `${ApiRoutes.Employees}/${encodeURIComponent(id)}`;

export const getEmployee = (id: string): Promise<EmployeeDetail> => apiRequest(employeePath(id));

export const updateEmployee = (
  person: EmployeeDetail,
  changes: EmployeeChanges,
): Promise<EmployeeDetail> =>
  apiRequest(employeePath(person.id), { method: 'PUT', body: changes, ifMatch: person.version });

export const deactivateEmployee = (person: EmployeeDetail): Promise<undefined> =>
  apiRequest(`${employeePath(person.id)}/deactivate`, { method: 'POST', ifMatch: person.version });

export const reactivateEmployee = (id: string): Promise<Credential> =>
  apiRequest(`${employeePath(id)}/reactivate`, { method: 'POST' });
