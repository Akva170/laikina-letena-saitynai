import { listQuery } from '../api/query';
import { useState } from 'react';
import {
    Link,
    useNavigate,
    useParams,
    useSearchParams,
} from 'react-router-dom';
import type { Animal, Page, Shelter } from '../api/types';
import {
    AnimalCard,
    Breadcrumbs,
    FilterForm,
    Pagination,
    State,
} from '../components/Common';
import { DeleteDialog, EntityEditor } from '../components/Editors';
import { PageSize } from '../components/Filters';
import { useResource, useUser } from '../hooks';

export function SheltersPage() {
    const user = useUser();
    const [params] = useSearchParams();
    const [creating, setCreating] = useState(false);
    const result = useResource<Page<Shelter>>(
        `/api/shelters?${listQuery(params)}`,
    );
    return (
        <>
            <div className="hero">
                <div>
                    <p className="eyebrow">LAIKINOS GLOBOS PARTNERIAI</p>
                    <h1>Prieglaudos</h1>
                    <p>
                        Susipažinkite su prieglaudomis ir jų globos ieškančiais
                        gyvūnais.
                    </p>
                </div>
                {user?.role === 'administrator' && (
                    <button onClick={() => setCreating(true)}>
                        + Pridėti prieglaudą
                    </button>
                )}
            </div>
            <FilterForm>
                <label>
                    Paieška
                    <input
                        name="search"
                        type="search"
                        maxLength={100}
                        defaultValue={params.get('search') ?? ''}
                        placeholder="Pavadinimas arba aprašymas"
                    />
                </label>
                <label>
                    Miestas
                    <input
                        name="city"
                        maxLength={100}
                        defaultValue={params.get('city') ?? ''}
                    />
                </label>
                <PageSize />
            </FilterForm>
            <State
                {...result}
                empty={result.data?.items.length === 0}
                retry={result.reload}
            />
            {result.data && (
                <>
                    <div className="card-grid">
                        {result.data.items.map((shelter) => (
                            <article
                                className="card shelter-card"
                                key={shelter.id}
                            >
                                <div
                                    className="shelter-mark"
                                    aria-hidden="true"
                                >
                                    {shelter.city.slice(0, 1)}
                                </div>
                                <p className="eyebrow">{shelter.city}</p>
                                <h2>
                                    <Link to={`/shelters/${shelter.id}`}>
                                        {shelter.name}
                                    </Link>
                                </h2>
                                <p className="clamp">{shelter.description}</p>
                                <Link
                                    className="card-link"
                                    to={`/shelters/${shelter.id}`}
                                >
                                    Informacija ir gyvūnai →
                                </Link>
                            </article>
                        ))}
                    </div>
                    <Pagination data={result.data} />
                </>
            )}
            {creating && (
                <EntityEditor
                    kind="shelters"
                    onClose={() => setCreating(false)}
                    onSaved={() => {
                        setCreating(false);
                        result.reload();
                    }}
                />
            )}
        </>
    );
}

export function ShelterPage() {
    const { id } = useParams();
    const [params] = useSearchParams();
    const user = useUser();
    const navigate = useNavigate();
    const [dialog, setDialog] = useState<'edit' | 'delete' | 'animal' | null>(
        null,
    );
    const result = useResource<Shelter>(`/api/shelters/${id}`);
    const animals = useResource<Page<Animal>>(
        `/api/shelters/${id}/animals?${listQuery(params)}`,
    );
    const shelter = result.data;
    const canManage =
        user?.role === 'administrator' ||
        (user?.role === 'shelterStaff' && user.shelterId === shelter?.id);
    return (
        <>
            <State {...result} retry={result.reload} />
            {shelter && (
                <>
                    <Breadcrumbs>
                        <Link to="/shelters">Prieglaudos</Link>
                        <span>/</span>
                        <span>{shelter.name}</span>
                    </Breadcrumbs>
                    <div className="hero">
                        <div>
                            <h1>{shelter.name}</h1>
                            <p>{shelter.city}</p>
                        </div>
                        <div className="actions">
                            {canManage && (
                                <button
                                    className="secondary"
                                    onClick={() => setDialog('edit')}
                                >
                                    Redaguoti
                                </button>
                            )}
                            {user?.role === 'administrator' && (
                                <button
                                    className="secondary danger-text"
                                    onClick={() => setDialog('delete')}
                                >
                                    Pašalinti
                                </button>
                            )}
                        </div>
                    </div>
                    <div className="shelter-layout">
                        <aside className="card sidebar">
                            <h2>Apie prieglaudą</h2>
                            <p className="preserve">{shelter.description}</p>
                            <h3>Kontaktai</h3>
                            <address>
                                {shelter.address}
                                <br />
                                {shelter.city}
                                <br />
                                <a href={`mailto:${shelter.email}`}>
                                    {shelter.email}
                                </a>
                                <br />
                                <a href={`tel:${shelter.phone}`}>
                                    {shelter.phone}
                                </a>
                            </address>
                        </aside>
                        <section>
                            <div className="section-heading">
                                <h2>Prieglaudos gyvūnai</h2>
                                {canManage && (
                                    <button onClick={() => setDialog('animal')}>
                                        + Pridėti gyvūną
                                    </button>
                                )}
                            </div>
                            <FilterForm>
                                <label>
                                    Paieška
                                    <input
                                        type="search"
                                        name="search"
                                        maxLength={100}
                                        defaultValue={
                                            params.get('search') ?? ''
                                        }
                                    />
                                </label>
                                <PageSize />
                            </FilterForm>
                            <State
                                {...animals}
                                empty={animals.data?.items.length === 0}
                                retry={animals.reload}
                            />
                            {animals.data && (
                                <>
                                    <div className="card-grid nested-grid">
                                        {animals.data.items.map((animal) => (
                                            <AnimalCard
                                                key={animal.id}
                                                animal={animal}
                                            />
                                        ))}
                                    </div>
                                    <Pagination data={animals.data} />
                                </>
                            )}
                        </section>
                    </div>
                    {dialog === 'edit' && (
                        <EntityEditor
                            kind="shelters"
                            initial={shelter}
                            onClose={() => setDialog(null)}
                            onSaved={() => {
                                setDialog(null);
                                result.reload();
                            }}
                        />
                    )}
                    {dialog === 'animal' && (
                        <EntityEditor
                            kind="animals"
                            parentId={shelter.id}
                            onClose={() => setDialog(null)}
                            onSaved={() => {
                                setDialog(null);
                                animals.reload();
                            }}
                        />
                    )}
                    {dialog === 'delete' && (
                        <DeleteDialog
                            path={`/api/shelters/${shelter.id}`}
                            name={shelter.name}
                            onClose={() => setDialog(null)}
                            onDeleted={() => void navigate('/shelters')}
                        />
                    )}
                </>
            )}
        </>
    );
}
