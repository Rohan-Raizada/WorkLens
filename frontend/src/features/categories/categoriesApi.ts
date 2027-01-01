import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';

export interface Category {
  id: string;
  code: string;
  name: string;
  description: string | null;
  sortOrder: number;
  isActive: boolean;
  version: string;
}

export interface CategoryInput {
  code: string;
  name: string;
  description: string;
  sortOrder: number;
}

const categoryPath = (id: string): string => `${ApiRoutes.Categories}/${encodeURIComponent(id)}`;

export const listCategories = (): Promise<Category[]> => apiRequest(ApiRoutes.Categories);

/** Creates when no category is given. The code is only ever sent on create. */
export const saveCategory = (
  category: Category | null,
  input: CategoryInput,
): Promise<Category> => {
  if (category === null) {
    return apiRequest(ApiRoutes.Categories, { method: 'POST', body: input });
  }
  const { name, description, sortOrder } = input;
  return apiRequest(categoryPath(category.id), {
    method: 'PUT',
    body: { name, description, sortOrder },
    ifMatch: category.version,
  });
};

export const setCategoryActive = (category: Category, isActive: boolean): Promise<Category> =>
  apiRequest(`${categoryPath(category.id)}/${isActive ? 'activate' : 'deactivate'}`, {
    method: 'POST',
    ifMatch: category.version,
  });
