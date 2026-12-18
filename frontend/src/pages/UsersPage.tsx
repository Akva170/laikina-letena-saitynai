import { listQuery } from '../api/query';
import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { allPages, errorMessage } from '../api/client';
import type { Page, Shelter, User } from '../api/types';
import { FilterForm, Pagination, State } from '../components/Common';
import { RoleDialog } from '../components/Editors';
import { PageSize, ShelterFilter } from '../components/Filters';
import { useResource, useUser } from '../hooks';
import { roleLabels } from '../labels';

export function UsersPage() {
    const current = useUser();
    const [params] = useSearchParams();
    const result = useResource<Page<User>>(
        `/api/users?${listQuery(params)}`,
        true,
    );
    const [editing, setEditing] = useState<User | null>(null);
    const [shelters, setShelters] = useState<Shelter[]>([]);
    const [error, setError] = useState('');
    useEffect(() => {
        const controller = new AbortController();
        void allPages<Shelter>('/api/shelters', controller.signal).then(
            setShelters,
            (error: unknown) => {
                if (!controller.signal.aborted) setError(errorMessage(error));
            },
        );
        return () => controller.abort();
    }, []);
    return (
        <>
            <div className="hero">
                <div>
                    <p className="eyebrow">ADMINISTRAVIMAS</p>
                    <h1>Naudotojai</h1>
                    <p>Priskirkite roles ir darbuotojų prieglaudas.</p>
                </div>
            </div>
            <FilterForm>
                <label>
                    Rolė
                    <select name="role" defaultValue={params.get('role') ?? ''}>
                        <option value="">Visos rolės</option>
                        {Object.entries(roleLabels).map(([role, label]) => (
                            <option key={role} value={role}>
                                {label}
                            </option>
                        ))}
                    </select>
                </label>
                <ShelterFilter />
                <PageSize />
            </FilterForm>
            {error && (
                <p className="error" role="alert">
                    Prieglaudų pasirinkimai nepasiekiami: {error}
                </p>
            )}
            <State
                {...result}
                empty={result.data?.items.length === 0}
                retry={result.reload}
            />
            {result.data && (
                <>
                    <div className="application-list">
                        {result.data.items.map((user) => (
                            <article key={user.id} className="card user-row">
                                <div>
                                    <h2>{user.name}</h2>
                                    <p>{user.email}</p>
                                </div>
                                <span>
                                    {roleLabels[user.role]}
                                    {user.shelterId
                                        ? ` · Prieglauda #${user.shelterId}`
                                        : ''}
                                </span>
                                <span className="badge">
                                    2FA{' '}
                                    {user.twoFactorEnabled
                                        ? 'įjungtas'
                                        : 'neįjungtas'}
                                </span>
                                {user.id !== current?.id ? (
                                    <button
                                        className="secondary"
                                        disabled={!!error}
                                        onClick={() => setEditing(user)}
                                    >
                                        Keisti rolę
                                    </button>
                                ) : (
                                    <span className="hint">Jūsų paskyra</span>
                                )}
                            </article>
                        ))}
                    </div>
                    <Pagination data={result.data} />
                </>
            )}
            {editing && (
                <RoleDialog
                    user={editing}
                    shelters={shelters}
                    onClose={() => setEditing(null)}
                    onSaved={() => {
                        setEditing(null);
                        result.reload();
                    }}
                />
            )}
        </>
    );
}
