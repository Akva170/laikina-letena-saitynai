import { useEffect, useState } from 'react';
import { api, allPages, json } from '../api/client';
import type { Animal, Application, Shelter, User } from '../api/types';
import { useNotice, useUser } from '../hooks';
import { MutationForm } from './Common';

type Kind = 'shelters' | 'animals' | 'foster-applications';
type Entity = Shelter | Animal | Application;
type Field = {
    name: string;
    label: string;
    type?: string;
    required?: boolean;
    max?: number;
    min?: number;
    options?: [string, string][];
};
const shelterFields: Field[] = [
    { name: 'name', label: 'Pavadinimas', min: 2, max: 120 },
    { name: 'description', label: 'Aprašymas', type: 'textarea', max: 2000 },
    { name: 'city', label: 'Miestas', min: 2, max: 100 },
    { name: 'address', label: 'Adresas', min: 2, max: 250 },
    { name: 'email', label: 'El. paštas', type: 'email', max: 254 },
    { name: 'phone', label: 'Telefono numeris', type: 'tel', min: 7, max: 30 },
];
const animalFields: Field[] = [
    { name: 'name', label: 'Vardas', max: 100 },
    {
        name: 'species',
        label: 'Rūšis',
        options: [
            ['dog', 'Šuo'],
            ['cat', 'Katė'],
            ['other', 'Kitas gyvūnas'],
        ],
    },
    {
        name: 'sex',
        label: 'Lytis',
        options: [
            ['female', 'Patelė'],
            ['male', 'Patinas'],
            ['unknown', 'Nenurodyta'],
        ],
    },
    {
        name: 'birthDate',
        label: 'Gimimo data (neprivaloma)',
        type: 'date',
        required: false,
    },
    { name: 'description', label: 'Aprašymas', type: 'textarea', max: 2000 },
    {
        name: 'photoUrl',
        label: 'Nuotraukos URL arba vietinis kelias (neprivaloma)',
        required: false,
        max: 1000,
    },
    {
        name: 'acceptingApplications',
        label: 'Priimti naujas globos paraiškas',
        type: 'checkbox',
    },
];
const applicationFields: Field[] = [
    { name: 'startDate', label: 'Globos pradžia', type: 'date' },
    { name: 'endDate', label: 'Globos pabaiga', type: 'date' },
    { name: 'phone', label: 'Telefono numeris', type: 'tel', min: 7, max: 30 },
    {
        name: 'conditions',
        label: 'Globos sąlygos',
        type: 'textarea',
        min: 5,
        max: 2000,
    },
];
export function EntityEditor({
    kind,
    initial,
    parentId,
    onSaved,
    onClose,
}: {
    kind: Kind;
    initial?: Entity;
    parentId?: number;
    onSaved: () => void;
    onClose: () => void;
}) {
    const user = useUser();
    const notice = useNotice();
    const [shelters, setShelters] = useState<Shelter[]>([]);
    const [optionsError, setOptionsError] = useState('');
    const needsShelters =
        kind === 'animals' &&
        !initial &&
        !parentId &&
        user?.role === 'administrator';
    useEffect(() => {
        if (!needsShelters) return;
        const controller = new AbortController();
        void allPages<Shelter>('/api/shelters', controller.signal).then(
            setShelters,
            () => {
                if (!controller.signal.aborted)
                    setOptionsError(
                        'Prieglaudų sąrašo gauti nepavyko. Uždarykite formą ir bandykite dar kartą.',
                    );
            },
        );
        return () => controller.abort();
    }, [needsShelters]);
    const values: Record<string, unknown> = initial
        ? { ...initial }
        : { species: 'dog', sex: 'unknown', acceptingApplications: true };
    const fields =
        kind === 'shelters'
            ? shelterFields
            : kind === 'animals'
              ? animalFields
              : applicationFields;
    const label =
        kind === 'shelters'
            ? 'prieglaudą'
            : kind === 'animals'
              ? 'gyvūną'
              : 'paraišką';
    async function submit(data: FormData) {
        if (optionsError) throw new Error(optionsError);
        const body: Record<string, unknown> = {};
        for (const field of fields) {
            const value = data.get(field.name);
            body[field.name] =
                field.type === 'checkbox'
                    ? value === 'on'
                    : value === '' && field.required === false
                      ? null
                      : value;
        }
        if (!initial && kind === 'animals')
            body.shelterId =
                parentId ??
                (user?.role === 'shelterStaff'
                    ? user.shelterId
                    : Number(data.get('shelterId')));
        if (!initial && kind === 'foster-applications')
            body.animalId = parentId;
        return api.request(
            `/api/${kind}${initial ? `/${initial.id}` : ''}`,
            json(initial ? 'PATCH' : 'POST', body),
        );
    }
    return (
        <MutationForm
            title={`${initial ? 'Redaguoti' : 'Pridėti'} ${label}`}
            action={
                !initial && kind === 'foster-applications'
                    ? 'Pateikti paraišką'
                    : 'Išsaugoti'
            }
            onClose={onClose}
            submit={submit}
            onSuccess={() => {
                notice('Duomenys išsaugoti.');
                onSaved();
            }}
        >
            {optionsError && (
                <p className="error" role="alert">
                    {optionsError}
                </p>
            )}
            {needsShelters && (
                <label>
                    Prieglauda
                    <select
                        name="shelterId"
                        aria-label="Prieglauda"
                        required
                        defaultValue=""
                    >
                        <option value="" disabled>
                            {shelters.length
                                ? 'Pasirinkite prieglaudą'
                                : 'Kraunamos prieglaudos…'}
                        </option>
                        {shelters.map((shelter) => (
                            <option key={shelter.id} value={shelter.id}>
                                {shelter.name}
                            </option>
                        ))}
                    </select>
                </label>
            )}
            {kind === 'foster-applications' && (
                <p className="hint">
                    Paraiška teikiama jūsų vardu. Pabaigos data turi būti
                    vėlesnė už pradžią.
                </p>
            )}
            {fields.map((field) => (
                <label
                    key={field.name}
                    className={field.type === 'checkbox' ? 'checkbox' : ''}
                >
                    {field.type !== 'checkbox' && field.label}
                    {field.options ? (
                        <select
                            aria-label={field.label}
                            name={field.name}
                            defaultValue={String(
                                values[field.name] ?? field.options[0]?.[0],
                            )}
                            required
                        >
                            {field.options.map(([value, label]) => (
                                <option key={value} value={value}>
                                    {label}
                                </option>
                            ))}
                        </select>
                    ) : field.type === 'textarea' ? (
                        <textarea
                            aria-label={field.label}
                            name={field.name}
                            defaultValue={String(values[field.name] ?? '')}
                            rows={4}
                            required
                            minLength={field.min}
                            maxLength={field.max}
                        />
                    ) : field.type === 'checkbox' ? (
                        <>
                            <input
                                aria-label={field.label}
                                type="checkbox"
                                name={field.name}
                                defaultChecked={Boolean(values[field.name])}
                            />
                            {field.label}
                        </>
                    ) : (
                        <input
                            aria-label={field.label}
                            name={field.name}
                            type={field.type ?? 'text'}
                            defaultValue={String(values[field.name] ?? '')}
                            required={field.required !== false}
                            minLength={field.min}
                            maxLength={field.max}
                            max={
                                field.name === 'birthDate'
                                    ? new Date().toISOString().slice(0, 10)
                                    : undefined
                            }
                        />
                    )}
                </label>
            ))}
        </MutationForm>
    );
}
export function DeleteDialog({
    path,
    name,
    onClose,
    onDeleted,
}: {
    path: string;
    name: string;
    onClose: () => void;
    onDeleted: () => void;
}) {
    const notice = useNotice();
    return (
        <MutationForm
            title="Pašalinti įrašą?"
            action="Pašalinti"
            danger
            onClose={onClose}
            submit={() => api.request(path, { method: 'DELETE' })}
            onSuccess={() => {
                notice('Įrašas pašalintas.');
                onDeleted();
            }}
        >
            <p>
                Bus pašalintas įrašas „{name}“. Šio veiksmo atšaukti negalima.
            </p>
            <p className="hint">
                Susiję įrašai ir būsenų apribojimai tikrinami serveryje.
                Konflikto atveju įrašas lieka nepakeistas.
            </p>
        </MutationForm>
    );
}
export function DecisionDialog({
    application,
    onClose,
    onSaved,
}: {
    application: Application;
    onClose: () => void;
    onSaved: () => void;
}) {
    const [status, setStatus] = useState(
        application.status === 'pending' ? 'approved' : 'completed',
    );
    const notice = useNotice();
    return (
        <MutationForm
            title={`Paraiškos #${application.id} sprendimas`}
            onClose={onClose}
            onSuccess={() => {
                notice('Sprendimas išsaugotas.');
                onSaved();
            }}
            submit={(data) =>
                api.request(
                    `/api/foster-applications/${application.id}/status`,
                    json('PATCH', {
                        status,
                        reason: String(data.get('reason') ?? '') || null,
                    }),
                )
            }
        >
            <label>
                Nauja būsena
                <select
                    aria-label="Nauja būsena"
                    name="status"
                    value={status}
                    onChange={(event) => setStatus(event.target.value)}
                >
                    {(application.status === 'pending'
                        ? [
                              ['approved', 'Patvirtinti'],
                              ['rejected', 'Atmesti'],
                          ]
                        : [
                              ['completed', 'Užbaigti globą'],
                              ['cancelled', 'Atšaukti globą'],
                          ]
                    ).map(([value, label]) => (
                        <option key={value} value={value}>
                            {label}
                        </option>
                    ))}
                </select>
            </label>
            <label>
                Priežastis{' '}
                {['rejected', 'cancelled'].includes(status)
                    ? '(privaloma)'
                    : '(neprivaloma)'}
                <textarea
                    name="reason"
                    rows={4}
                    required={['rejected', 'cancelled'].includes(status)}
                    maxLength={2000}
                />
            </label>
            {status === 'approved' && (
                <p className="hint">
                    Patvirtinus naujos paraiškos šiam gyvūnui bus uždarytos.
                    Vienu metu gali galioti viena globa.
                </p>
            )}
        </MutationForm>
    );
}
export function RoleDialog({
    user,
    shelters,
    onClose,
    onSaved,
}: {
    user: User;
    shelters: Shelter[];
    onClose: () => void;
    onSaved: () => void;
}) {
    const [role, setRole] = useState(user.role);
    const notice = useNotice();
    return (
        <MutationForm
            title={`Paskyros „${user.name}“ rolė`}
            onClose={onClose}
            onSuccess={() => {
                notice('Rolė išsaugota. Pakeistos paskyros sesijos atšauktos.');
                onSaved();
            }}
            submit={(data) =>
                api.request(
                    `/api/users/${user.id}/role`,
                    json('PATCH', {
                        role,
                        shelterId:
                            role === 'shelterStaff'
                                ? Number(data.get('shelterId'))
                                : null,
                    }),
                )
            }
        >
            <label>
                Rolė
                <select
                    aria-label="Rolė"
                    value={role}
                    onChange={(event) =>
                        setRole(event.target.value as User['role'])
                    }
                >
                    <option value="caregiver">Globėjas</option>
                    <option value="shelterStaff">
                        Prieglaudos darbuotojas
                    </option>
                    <option value="administrator">Administratorius</option>
                </select>
            </label>
            {role === 'shelterStaff' && (
                <label>
                    Prieglauda
                    <select
                        aria-label="Prieglauda"
                        name="shelterId"
                        required
                        defaultValue={user.shelterId ?? ''}
                    >
                        <option value="" disabled>
                            Pasirinkite prieglaudą
                        </option>
                        {shelters.map((shelter) => (
                            <option key={shelter.id} value={shelter.id}>
                                {shelter.name}
                            </option>
                        ))}
                    </select>
                </label>
            )}
            <p className="hint">
                Pakeitus rolę arba prieglaudą, naudotojui reikės prisijungti iš
                naujo.
            </p>
        </MutationForm>
    );
}
