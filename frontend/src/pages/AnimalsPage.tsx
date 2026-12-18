import { listQuery } from '../api/query';
import { useState } from 'react';
import {
    Link,
    useNavigate,
    useParams,
    useSearchParams,
} from 'react-router-dom';
import type { Animal, Page } from '../api/types';
import {
    AnimalCard,
    AnimalImage,
    Breadcrumbs,
    FilterForm,
    Pagination,
    State,
} from '../components/Common';
import { DeleteDialog, EntityEditor } from '../components/Editors';
import { PageSize, ShelterFilter } from '../components/Filters';
import { useResource, useUser } from '../hooks';

export function AnimalsPage() {
    const user = useUser();
    const [params] = useSearchParams();
    const [creating, setCreating] = useState(false);
    const result = useResource<Page<Animal>>(
        `/api/animals?${listQuery(params)}`,
    );
    return (
        <>
            <section className="hero">
                <div>
                    <p className="eyebrow">LAIKINA GLOBA</p>
                    <h1>Vieta namuose. Laikas kartu.</h1>
                    <p>
                        Raskite gyvūną, kuriam galite suteikti laikiną globą.
                        <br />
                        Susipažinkite su juo ir pateikite paraišką prieglaudai.
                    </p>
                </div>
                <span className="badge">Viešas katalogas</span>
            </section>
            <FilterForm>
                <label>
                    Paieška
                    <input
                        name="search"
                        type="search"
                        maxLength={100}
                        placeholder="Vardas arba aprašymas"
                        defaultValue={params.get('search') ?? ''}
                    />
                </label>
                <label>
                    Rūšis
                    <select
                        name="species"
                        defaultValue={params.get('species') ?? ''}
                    >
                        <option value="">Visos rūšys</option>
                        <option value="dog">Šuo</option>
                        <option value="cat">Katė</option>
                        <option value="other">Kitas gyvūnas</option>
                    </select>
                </label>
                <ShelterFilter />
                <label>
                    Lytis
                    <select name="sex" defaultValue={params.get('sex') ?? ''}>
                        <option value="">Visos</option>
                        <option value="female">Patelė</option>
                        <option value="male">Patinas</option>
                        <option value="unknown">Nenurodyta</option>
                    </select>
                </label>
                <label>
                    Paraiškų priėmimas
                    <select
                        name="acceptingApplications"
                        defaultValue={params.get('acceptingApplications') ?? ''}
                    >
                        <option value="">Visi gyvūnai</option>
                        <option value="true">Priimamos</option>
                        <option value="false">Nepriimamos</option>
                    </select>
                </label>
                <PageSize />
            </FilterForm>
            <div className="section-heading">
                <h2>Gyvūnai</h2>
                {user && user.role !== 'caregiver' && (
                    <button onClick={() => setCreating(true)}>
                        + Pridėti gyvūną
                    </button>
                )}
            </div>
            <State
                {...result}
                empty={result.data?.items.length === 0}
                retry={result.reload}
            />
            {result.data && (
                <>
                    <div className="card-grid">
                        {result.data.items.map((animal) => (
                            <AnimalCard key={animal.id} animal={animal} />
                        ))}
                    </div>
                    <Pagination data={result.data} />
                </>
            )}
            {creating && (
                <EntityEditor
                    kind="animals"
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

export function AnimalPage() {
    const { id } = useParams();
    const user = useUser();
    const navigate = useNavigate();
    const [dialog, setDialog] = useState<'edit' | 'delete' | 'apply' | null>(
        null,
    );
    const result = useResource<Animal>(`/api/animals/${id}`);
    const animal = result.data;
    const canManage =
        user?.role === 'administrator' ||
        (user?.role === 'shelterStaff' && user.shelterId === animal?.shelterId);
    return (
        <>
            <State {...result} retry={result.reload} />
            {animal && (
                <>
                    <Breadcrumbs>
                        <Link to="/shelters">Prieglaudos</Link>
                        <span>/</span>
                        <Link to={`/shelters/${animal.shelterId}`}>
                            {animal.shelter.name}
                        </Link>
                        <span>/</span>
                        <span>{animal.name}</span>
                    </Breadcrumbs>
                    <div className="detail-grid">
                        <AnimalImage key={animal.photoUrl} animal={animal} />
                        <section>
                            <p className="eyebrow">GYVŪNO INFORMACIJA</p>
                            <h1>{animal.name}</h1>
                            <span className="badge">
                                {animal.acceptingApplications
                                    ? 'Ieško globos'
                                    : 'Naujos paraiškos nepriimamos'}
                            </span>
                            <dl>
                                <div>
                                    <dt>Rūšis</dt>
                                    <dd>
                                        {
                                            {
                                                dog: 'Šuo',
                                                cat: 'Katė',
                                                other: 'Kitas gyvūnas',
                                            }[animal.species]
                                        }
                                    </dd>
                                </div>
                                <div>
                                    <dt>Lytis</dt>
                                    <dd>
                                        {
                                            {
                                                female: 'Patelė',
                                                male: 'Patinas',
                                                unknown: 'Nenurodyta',
                                            }[animal.sex]
                                        }
                                    </dd>
                                </div>
                                <div>
                                    <dt>Gimimo data</dt>
                                    <dd>{animal.birthDate ?? 'Nenurodyta'}</dd>
                                </div>
                                <div>
                                    <dt>Prieglauda</dt>
                                    <dd>
                                        <Link
                                            to={`/shelters/${animal.shelterId}`}
                                        >
                                            {animal.shelter.name}
                                        </Link>
                                    </dd>
                                </div>
                            </dl>
                            {animal.acceptingApplications &&
                                (!user ? (
                                    <Link
                                        className="button"
                                        to={`/login?returnTo=/animals/${animal.id}`}
                                    >
                                        Prisijungti ir pateikti paraišką
                                    </Link>
                                ) : user.role === 'caregiver' ? (
                                    <button onClick={() => setDialog('apply')}>
                                        Pateikti globos paraišką
                                    </button>
                                ) : null)}
                            {canManage && (
                                <div className="actions">
                                    <button
                                        className="secondary"
                                        onClick={() => setDialog('edit')}
                                    >
                                        Redaguoti
                                    </button>
                                    <button
                                        className="secondary danger-text"
                                        onClick={() => setDialog('delete')}
                                    >
                                        Pašalinti
                                    </button>
                                    <Link
                                        className="button secondary"
                                        to={`/shelters/${animal.shelterId}/animals/${animal.id}/applications`}
                                    >
                                        Gyvūno paraiškos
                                    </Link>
                                </div>
                            )}
                        </section>
                    </div>
                    <section className="prose">
                        <h2>Apie gyvūną</h2>
                        <p>{animal.description}</p>
                    </section>
                    {dialog === 'edit' && (
                        <EntityEditor
                            kind="animals"
                            initial={animal}
                            onClose={() => setDialog(null)}
                            onSaved={() => {
                                setDialog(null);
                                result.reload();
                            }}
                        />
                    )}
                    {dialog === 'apply' && (
                        <EntityEditor
                            kind="foster-applications"
                            parentId={animal.id}
                            onClose={() => setDialog(null)}
                            onSaved={() => {
                                setDialog(null);
                                void navigate('/applications');
                            }}
                        />
                    )}
                    {dialog === 'delete' && (
                        <DeleteDialog
                            path={`/api/animals/${animal.id}`}
                            name={animal.name}
                            onClose={() => setDialog(null)}
                            onDeleted={() => void navigate('/animals')}
                        />
                    )}
                </>
            )}
        </>
    );
}
