import { useQuery } from '@tanstack/react-query';
import { useAuth } from '@/features/auth/AuthContext';
import { listPeople, type Person } from '@/features/projects/projectsApi';

/** Who can be chosen as an owner, and whether the signed-in person is one of them. */
export function useOwners(enabled: boolean): { owners: Person[]; includesMe: boolean } {
  const { state } = useAuth();
  const people = useQuery({ queryKey: ['projects', 'people'], queryFn: listPeople, enabled });
  const owners = (people.data ?? []).filter((person) => person.canOwn);
  const myId = state.status === 'authenticated' ? state.user.id : '';
  return { owners, includesMe: owners.some((person) => person.id === myId) };
}
