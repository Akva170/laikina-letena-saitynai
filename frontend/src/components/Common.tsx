import { useEffect, useId, useRef, useState } from 'react';
import type { FormEvent, ReactNode } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { errorMessage } from '../api/client';
import type { Animal, Page } from '../api/types';
import { Icon } from './Icon';

export function State({
    loading,
    error,
    empty,
    retry,
}: {
    loading: boolean;
    error: string;
    empty?: boolean;
    retry: () => void;
}) {
    if (loading)
        return (
            <div className="state" role="status">
                <span className="spinner" /> Kraunama…
            </div>
        );
    if (error)
        return (
            <div className="state error" role="alert">
                <p>{error}</p>
                <button onClick={retry}>Bandyti dar kartą</button>
            </div>
        );
    if (empty)
        return (
            <div className="state">
                <h2>Įrašų nerasta</h2>
                <p>Pakeiskite filtrus arba grįžkite į sąrašą.</p>
            </div>
        );
    return null;
}
export function Pagination({ data }: { data: Page<unknown> }) {
    const [params, setParams] = useSearchParams();
    function move(page: number) {
        const next = new URLSearchParams(params);
        next.set('page', String(page));
        setParams(next);
    }
    return (
        <nav className="pagination" aria-label="Puslapiai">
            <button
                className="secondary"
                disabled={data.page <= 1}
                onClick={() => move(data.page - 1)}
            >
                ← Ankstesnis
            </button>
            <span>
                {data.page} / {Math.max(1, data.totalPages)} · Įrašų:{' '}
                {data.totalCount}
            </span>
            <button
                className="secondary"
                disabled={data.page >= data.totalPages}
                onClick={() => move(data.page + 1)}
            >
                Kitas →
            </button>
        </nav>
    );
}
export function AnimalImage({ animal }: { animal: Animal }) {
    const [failedSources, setFailedSources] = useState<string[]>([]);
    // The shipped synthetic URLs do not have assets. Never request known example hosts.
    const synthetic =
        !animal.photoUrl ||
        /(?:example\.(?:com|test)|example\.org)/i.test(animal.photoUrl) ||
        /^\/images\/animal-\d+\.jpg$/.test(animal.photoUrl);
    const species = ['cat', 'dog'].includes(animal.species)
        ? animal.species
        : 'animal';
    const samplePhoto =
        species === 'animal'
            ? null
            : `/images/${species}${(Math.floor((animal.id - 1) / 2) % 2) + 1}.jpg`;
    const illustration = `/images/${species}.svg`;
    const suppliedPhoto = synthetic ? null : animal.photoUrl;
    const src =
        [suppliedPhoto, samplePhoto, illustration].find(
            (source) => source && !failedSources.includes(source),
        ) || illustration;
    const isIllustration = src === illustration;
    return (
        <figure className="animal-picture">
            <img
                src={src}
                onError={() =>
                    setFailedSources((sources) =>
                        sources.includes(src) ? sources : [...sources, src],
                    )
                }
                alt={
                    isIllustration
                        ? `Gyvūno iliustracija: ${animal.name}`
                        : animal.name
                }
                loading="lazy"
                referrerPolicy="no-referrer"
            />
            <figcaption>
                {isIllustration
                    ? 'Gyvūno iliustracija'
                    : src === suppliedPhoto
                      ? 'Prieglaudos pateikta nuotrauka'
                      : 'Pavyzdinė gyvūno nuotrauka'}
            </figcaption>
        </figure>
    );
}
export function AnimalCard({ animal }: { animal: Animal }) {
    const species: Record<string, string> = {
        dog: 'Šuo',
        cat: 'Katė',
        other: 'Kitas gyvūnas',
    };
    const sex: Record<string, string> = {
        female: 'Patelė',
        male: 'Patinas',
        unknown: 'Lytis nenurodyta',
    };
    return (
        <article className="card animal-card">
            <Link to={`/animals/${animal.id}`} tabIndex={-1} aria-hidden="true">
                <AnimalImage animal={animal} />
            </Link>
            <div className="card-body">
                <div className="split">
                    <h2>
                        <Link to={`/animals/${animal.id}`}>{animal.name}</Link>
                    </h2>
                    <span
                        className={`badge ${animal.acceptingApplications ? '' : 'muted'}`}
                    >
                        {animal.acceptingApplications
                            ? 'Ieško globos'
                            : 'Paraiškos uždarytos'}
                    </span>
                </div>
                <p>
                    {species[animal.species]} · {sex[animal.sex]}
                </p>
                <Link
                    className="subtle-link"
                    to={`/shelters/${animal.shelterId}`}
                >
                    {animal.shelter.name} · {animal.shelter.city}
                </Link>
                <Link className="card-link" to={`/animals/${animal.id}`}>
                    Susipažinti →
                </Link>
            </div>
        </article>
    );
}
export function Modal({
    title,
    children,
    onClose,
    busy = false,
}: {
    title: string;
    children: ReactNode;
    onClose: () => void;
    busy?: boolean;
}) {
    const ref = useRef<HTMLDialogElement>(null);
    const titleId = useId();
    useEffect(() => {
        const opener = document.activeElement;
        const dialog = ref.current!;
        const overflow = document.body.style.overflow;
        document.body.style.overflow = 'hidden';
        dialog.showModal();
        return () => {
            dialog.close();
            document.body.style.overflow = overflow;
            if (opener instanceof HTMLElement && opener.isConnected)
                opener.focus();
        };
    }, []);
    return (
        <dialog
            ref={ref}
            aria-labelledby={titleId}
            tabIndex={-1}
            onKeyDown={(event) => {
                if (
                    event.key !== 'Tab' ||
                    event.ctrlKey ||
                    event.altKey ||
                    event.metaKey
                )
                    return;
                const controls = [
                    ...event.currentTarget.querySelectorAll<HTMLElement>(
                        'button:not(:disabled), input:not(:disabled), select:not(:disabled), textarea:not(:disabled), a[href], [tabindex]:not([tabindex="-1"])',
                    ),
                ].filter((element) => element.getClientRects().length > 0);
                const first = controls[0],
                    last = controls[controls.length - 1];
                if (!first || !last) {
                    event.preventDefault();
                    event.currentTarget.focus();
                    return;
                }
                if (event.shiftKey && document.activeElement === first) {
                    event.preventDefault();
                    last.focus();
                } else if (!event.shiftKey && document.activeElement === last) {
                    event.preventDefault();
                    first.focus();
                }
            }}
            onCancel={(event) => {
                event.preventDefault();
                if (!busy) onClose();
            }}
        >
            <header className="dialog-header">
                <h2 id={titleId}>{title}</h2>
                <button
                    className="icon-button"
                    type="button"
                    aria-label="Uždaryti"
                    disabled={busy}
                    onClick={onClose}
                >
                    <Icon name="close" />
                </button>
            </header>
            {children}
        </dialog>
    );
}
export function MutationForm({
    children,
    submit,
    onSuccess,
    onClose,
    title,
    action = 'Išsaugoti',
    danger = false,
}: {
    children: ReactNode;
    submit: (data: FormData) => Promise<unknown>;
    onSuccess: () => void;
    onClose: () => void;
    title: string;
    action?: string;
    danger?: boolean;
}) {
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const errorRef = useRef<HTMLDivElement>(null);
    async function handle(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        if (busy) return;
        const data = new FormData(event.currentTarget);
        setBusy(true);
        setError('');
        try {
            await submit(data);
            onSuccess();
        } catch (error) {
            setError(errorMessage(error));
            requestAnimationFrame(() => errorRef.current?.focus());
        } finally {
            setBusy(false);
        }
    }
    return (
        <Modal title={title} onClose={onClose} busy={busy}>
            <form onSubmit={(event) => void handle(event)}>
                <div className="dialog-body">
                    <div ref={errorRef} tabIndex={-1}>
                        {error && (
                            <p className="error" role="alert">
                                {error}
                            </p>
                        )}
                    </div>
                    <fieldset disabled={busy}>{children}</fieldset>
                </div>
                <footer className="dialog-actions">
                    <button
                        type="button"
                        className="secondary"
                        onClick={onClose}
                        disabled={busy}
                    >
                        Atšaukti
                    </button>
                    <button className={danger ? 'danger' : ''} disabled={busy}>
                        {busy ? 'Vykdoma…' : action}
                    </button>
                </footer>
            </form>
        </Modal>
    );
}
export function Breadcrumbs({ children }: { children: ReactNode }) {
    return (
        <nav className="breadcrumbs" aria-label="Kelias">
            {children}
        </nav>
    );
}
export function FilterForm({ children }: { children: ReactNode }) {
    const [params, setParams] = useSearchParams();
    return (
        <form
            className="filters"
            key={params.toString()}
            onSubmit={(event) => {
                event.preventDefault();
                const data = new FormData(event.currentTarget);
                const next = new URLSearchParams();
                for (const [name, value] of data) {
                    if (typeof value === 'string' && value.trim())
                        next.set(name, value.trim());
                }
                next.set('page', '1');
                setParams(next);
            }}
        >
            {children}
            <div className="filter-actions">
                <button>Filtruoti</button>
                <button
                    className="text-button"
                    type="button"
                    onClick={() => setParams({})}
                >
                    Išvalyti
                </button>
            </div>
        </form>
    );
}
export function Restricted({ admin = false }: { admin?: boolean }) {
    return (
        <div className="state">
            <h1>
                {admin
                    ? 'Reikalinga administratoriaus prieiga'
                    : 'Prisijunkite, kad galėtumėte tęsti'}
            </h1>
            <p>
                Šis puslapis skirtas prisijungusiai paskyrai su reikiamomis
                teisėmis.
            </p>
            <Link className="button" to="/login">
                Prisijungti
            </Link>
        </div>
    );
}
