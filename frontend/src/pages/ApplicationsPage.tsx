import { listQuery } from '../api/query';
import { useState } from 'react';
import {
    Link,
    useNavigate,
    useParams,
    useSearchParams,
} from 'react-router-dom';
import type { Animal, Application, Page } from '../api/types';
import {
    Breadcrumbs,
    FilterForm,
    Pagination,
    State,
} from '../components/Common';
import {
    DecisionDialog,
    DeleteDialog,
    EntityEditor,
} from '../components/Editors';
import { PageSize, ShelterFilter } from '../components/Filters';
import { useResource, useUser } from '../hooks';
import { statusLabels } from '../labels';

export function ApplicationsPage() {
    const user = useUser();
    const [selectedId, setSelectedId] = useState<number | null>(null);
    const { shelterId, animalId } = useParams();
    const [params] = useSearchParams();
    const nested = shelterId && animalId;
    const prefix = nested
        ? `/shelters/${shelterId}/animals/${animalId}/applications`
        : '/applications';
    const apiPath = nested
        ? `/api/shelters/${shelterId}/animals/${animalId}/foster-applications`
        : '/api/foster-applications';
    const result = useResource<Page<Application>>(
        `${apiPath}?${listQuery(params)}`,
        true,
    );
    return (
        <>
            {nested && (
                <Breadcrumbs>
                    <Link to="/shelters">Prieglaudos</Link>
                    <span>/</span>
                    <Link to={`/shelters/${shelterId}`}>
                        Prieglauda #{shelterId}
                    </Link>
                    <span>/</span>
                    <Link to={`/animals/${animalId}`}>Gyvūnas #{animalId}</Link>
                    <span>/</span>
                    <span>Paraiškos</span>
                </Breadcrumbs>
            )}
            <div className="hero">
                <div>
                    <p className="eyebrow">
                        {user?.role === 'caregiver'
                            ? 'MANO GLOBA'
                            : 'PARAIŠKŲ VALDYMAS'}
                    </p>
                    <h1>Globos paraiškos</h1>
                    <p>
                        {user?.role === 'caregiver'
                            ? 'Čia matomos tik jūsų pateiktos paraiškos.'
                            : user?.role === 'shelterStaff'
                              ? 'Jūsų prieglaudos paraiškos ir jų sprendimai.'
                              : 'Visų prieglaudų globos paraiškos.'}
                    </p>
                </div>
                {user?.role === 'caregiver' && (
                    <Link className="button" to="/animals">
                        Rasti gyvūną paraiškai
                    </Link>
                )}
            </div>
            <FilterForm>
                <label>
                    Būsena
                    <select
                        name="status"
                        defaultValue={params.get('status') ?? ''}
                    >
                        <option value="">Visos būsenos</option>
                        {Object.entries(statusLabels).map(([value, label]) => (
                            <option key={value} value={value}>
                                {label}
                            </option>
                        ))}
                    </select>
                </label>
                {!nested && (
                    <>
                        <label>
                            Gyvūno ID
                            <input
                                type="number"
                                min="1"
                                step="1"
                                name="animalId"
                                defaultValue={params.get('animalId') ?? ''}
                            />
                        </label>
                        <ShelterFilter />
                    </>
                )}
                <PageSize />
            </FilterForm>
            <State
                {...result}
                empty={result.data?.items.length === 0}
                retry={result.reload}
            />
            {result.data && (
                <>
                    <div className="applications-layout">
                        <div className="application-list">
                            {result.data.items.map((application) => (
                                <article
                                    className="card application-row"
                                    key={application.id}
                                >
                                    <div>
                                        <h2>
                                            <Link
                                                to={`${prefix}/${application.id}`}
                                            >
                                                Paraiška #{application.id}
                                            </Link>
                                        </h2>
                                        <Link
                                            to={`/animals/${application.animalId}`}
                                        >
                                            Gyvūnas #{application.animalId}
                                        </Link>
                                    </div>
                                    <p>
                                        {application.startDate} –{' '}
                                        {application.endDate}
                                    </p>
                                    <span
                                        className={`badge ${application.status}`}
                                    >
                                        {statusLabels[application.status]}
                                    </span>
                                    <button
                                        className="secondary"
                                        aria-pressed={
                                            selectedId === application.id
                                        }
                                        onClick={() =>
                                            setSelectedId(application.id)
                                        }
                                        aria-label={`Rodyti paraiškos #${application.id} santrauką`}
                                    >
                                        Santrauka →
                                    </button>
                                </article>
                            ))}
                        </div>
                        {result.data.items.length > 0 && (
                            <ApplicationPreview
                                application={
                                    result.data.items.find(
                                        (item) => item.id === selectedId,
                                    ) ?? result.data.items[0]!
                                }
                                prefix={prefix}
                            />
                        )}
                    </div>
                    <Pagination data={result.data} />
                </>
            )}
        </>
    );
}

function ApplicationPreview({
    application,
    prefix,
}: {
    application: Application;
    prefix: string;
}) {
    const animal = useResource<Animal>(`/api/animals/${application.animalId}`);
    return (
        <aside className="card application-preview">
            <p className="eyebrow">PARAIŠKOS SANTRAUKA</p>
            <h2>
                Paraiška #{application.id} ·{' '}
                {animal.data?.name ?? `Gyvūnas #${application.animalId}`}
            </h2>
            <span className={`badge ${application.status}`}>
                {statusLabels[application.status]}
            </span>
            <dl>
                <div>
                    <dt>Globėjas</dt>
                    <dd>#{application.applicantId}</dd>
                </div>
                <div>
                    <dt>Telefonas</dt>
                    <dd>{application.phone}</dd>
                </div>
                <div>
                    <dt>Laikotarpis</dt>
                    <dd>
                        {application.startDate} – {application.endDate}
                    </dd>
                </div>
            </dl>
            <h3>Globos sąlygos</h3>
            <p className="preserve">{application.conditions}</p>
            <Link className="button" to={`${prefix}/${application.id}`}>
                Atverti paraišką →
            </Link>
        </aside>
    );
}

export function ApplicationPage() {
    const { id, shelterId, animalId } = useParams();
    const user = useUser();
    const navigate = useNavigate();
    const [dialog, setDialog] = useState<'edit' | 'delete' | 'decision' | null>(
        null,
    );
    const nested = shelterId && animalId;
    const path = nested
        ? `/api/shelters/${shelterId}/animals/${animalId}/foster-applications/${id}`
        : `/api/foster-applications/${id}`;
    const result = useResource<Application>(path, true);
    const application = result.data;
    const animal = useResource<Animal>(
        application ? `/api/animals/${application.animalId}` : null,
    );
    const isAdmin = user?.role === 'administrator';
    const own =
        user?.role === 'caregiver' && user.id === application?.applicantId;
    const edit = application?.status === 'pending' && (isAdmin || own);
    const remove =
        application &&
        ((isAdmin && application.status !== 'approved') ||
            (own && application.status === 'pending'));
    const decide =
        application &&
        ['pending', 'approved'].includes(application.status) &&
        (isAdmin ||
            (user?.role === 'shelterStaff' &&
                user.shelterId === animal.data?.shelterId));
    return (
        <>
            <State {...result} retry={result.reload} />
            {application && (
                <>
                    <Breadcrumbs>
                        <Link to="/shelters">Prieglaudos</Link>
                        <span>/</span>
                        {animal.data && (
                            <>
                                <Link to={`/shelters/${animal.data.shelterId}`}>
                                    {animal.data.shelter.name}
                                </Link>
                                <span>/</span>
                            </>
                        )}
                        <Link to={`/animals/${application.animalId}`}>
                            {animal.data?.name ??
                                `Gyvūnas #${application.animalId}`}
                        </Link>
                        <span>/</span>
                        <Link
                            to={
                                nested
                                    ? `/shelters/${shelterId}/animals/${animalId}/applications`
                                    : '/applications'
                            }
                        >
                            Paraiškos
                        </Link>
                        <span>/</span>
                        <span>#{application.id}</span>
                    </Breadcrumbs>
                    <div className="hero">
                        <div>
                            <p className="eyebrow">GLOBOS INFORMACIJA</p>
                            <h1>Paraiška #{application.id}</h1>
                            <span className={`badge ${application.status}`}>
                                {statusLabels[application.status]}
                            </span>
                        </div>
                        <div className="actions">
                            {edit && (
                                <button
                                    className="secondary"
                                    onClick={() => setDialog('edit')}
                                >
                                    Redaguoti
                                </button>
                            )}
                            {remove && (
                                <button
                                    className="secondary danger-text"
                                    onClick={() => setDialog('delete')}
                                >
                                    Pašalinti
                                </button>
                            )}
                            {decide && (
                                <button onClick={() => setDialog('decision')}>
                                    Priimti sprendimą
                                </button>
                            )}
                        </div>
                    </div>
                    <section className="card prose">
                        <h2>Globos paraiška</h2>
                        <dl>
                            <div>
                                <dt>Gyvūnas</dt>
                                <dd>
                                    <Link
                                        to={`/animals/${application.animalId}`}
                                    >
                                        {animal.data?.name ??
                                            `#${application.animalId}`}
                                    </Link>
                                </dd>
                            </div>
                            <div>
                                <dt>Globėjo ID</dt>
                                <dd>{application.applicantId}</dd>
                            </div>
                            <div>
                                <dt>Laikotarpis</dt>
                                <dd>
                                    {application.startDate} –{' '}
                                    {application.endDate}
                                </dd>
                            </div>
                            <div>
                                <dt>Telefonas</dt>
                                <dd>{application.phone}</dd>
                            </div>
                        </dl>
                        <h3>Globos sąlygos</h3>
                        <p className="preserve">{application.conditions}</p>
                        {application.decisionNote && (
                            <>
                                <h3>Sprendimo priežastis</h3>
                                <p className="preserve">
                                    {application.decisionNote}
                                </p>
                            </>
                        )}
                    </section>
                    {dialog === 'edit' && (
                        <EntityEditor
                            kind="foster-applications"
                            initial={application}
                            onClose={() => setDialog(null)}
                            onSaved={() => {
                                setDialog(null);
                                result.reload();
                            }}
                        />
                    )}
                    {dialog === 'delete' && (
                        <DeleteDialog
                            path={`/api/foster-applications/${application.id}`}
                            name={`Paraiška #${application.id}`}
                            onClose={() => setDialog(null)}
                            onDeleted={() => void navigate('/applications')}
                        />
                    )}
                    {dialog === 'decision' && (
                        <DecisionDialog
                            application={application}
                            onClose={() => setDialog(null)}
                            onSaved={() => {
                                setDialog(null);
                                result.reload();
                                animal.reload();
                            }}
                        />
                    )}
                </>
            )}
        </>
    );
}
