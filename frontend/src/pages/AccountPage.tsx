import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { api, errorMessage, json } from '../api/client';
import type { Setup } from '../api/types';
import { Modal, MutationForm } from '../components/Common';
import { useNotice, useUser } from '../hooks';
import { roleLabels } from '../labels';

export function AccountPage() {
    const user = useUser();
    const notice = useNotice();
    const navigate = useNavigate();
    const [error, setError] = useState('');
    const [busy, setBusy] = useState(false);
    const [setup, setSetup] = useState<Setup | null>(null);
    const [recovery, setRecovery] = useState<string[] | null>(null);
    const [disable, setDisable] = useState(false);
    const [proof, setProof] = useState('twoFactorCode');
    async function action(run: () => Promise<void>) {
        setBusy(true);
        setError('');
        try {
            await run();
        } catch (error) {
            setError(errorMessage(error));
        } finally {
            setBusy(false);
        }
    }
    if (!user) return null;
    return (
        <>
            <div className="hero">
                <div>
                    <p className="eyebrow">MANO PASKYRA</p>
                    <h1>{user.name}</h1>
                    <p>{roleLabels[user.role]}</p>
                </div>
                <button
                    className="secondary"
                    disabled={busy}
                    onClick={() =>
                        void action(async () => {
                            await api.logout();
                            notice('Atsijungėte. Serverio sesija atšaukta.');
                            void navigate('/animals');
                        })
                    }
                >
                    Atsijungti
                </button>
            </div>
            {error && (
                <p className="error" role="alert">
                    {error}
                </p>
            )}
            <div className="detail-grid">
                <section className="card prose">
                    <h2>Paskyros informacija</h2>
                    <dl>
                        <div>
                            <dt>El. paštas</dt>
                            <dd>{user.email}</dd>
                        </div>
                        <div>
                            <dt>Rolė</dt>
                            <dd>{roleLabels[user.role]}</dd>
                        </div>
                        {user.shelterId && (
                            <div>
                                <dt>Prieglauda</dt>
                                <dd>
                                    <Link to={`/shelters/${user.shelterId}`}>
                                        Priskirta prieglauda #{user.shelterId}
                                    </Link>
                                </dd>
                            </div>
                        )}
                    </dl>
                    <p className="hint">
                        Prisijungimas saugomas tik šio puslapio atmintyje.
                        Perkrovus puslapį reikės prisijungti iš naujo.
                    </p>
                    <button
                        className="secondary"
                        disabled={busy}
                        onClick={() =>
                            void action(async () => {
                                await api.refresh();
                                await api.loadProfile();
                                notice('Sesijos žetonai atnaujinti.');
                            })
                        }
                    >
                        Atnaujinti sesiją
                    </button>
                    {user.role === 'administrator' && (
                        <p>
                            <Link to="/users">Valdyti naudotojų roles →</Link>
                        </p>
                    )}
                </section>
                <section className="card prose">
                    <h2>Dviejų veiksnių autentifikavimas</h2>
                    <span className="badge">
                        {user.twoFactorEnabled ? 'Įjungtas' : 'Neįjungtas'}
                    </span>
                    <p>
                        Prisijungimą galite papildomai apsaugoti autentifikavimo
                        programėle ir vienkartiniais atsarginiais kodais.
                    </p>
                    {user.twoFactorEnabled ? (
                        <button
                            className="secondary"
                            onClick={() => {
                                setProof('twoFactorCode');
                                setDisable(true);
                            }}
                        >
                            Išjungti 2FA
                        </button>
                    ) : (
                        <button
                            disabled={busy}
                            onClick={() =>
                                void action(async () =>
                                    setSetup(
                                        await api.request<Setup>(
                                            '/api/auth/two-factor/setup',
                                            { method: 'POST' },
                                        ),
                                    ),
                                )
                            }
                        >
                            Paruošti 2FA
                        </button>
                    )}
                </section>
            </div>
            {setup && (
                <MutationForm
                    title="Įjungti 2FA"
                    action="Įjungti"
                    onClose={() => setSetup(null)}
                    onSuccess={() => {
                        setSetup(null);
                        void api.loadProfile().catch(() => {
                            setError(
                                '2FA įjungtas. Profilio atnaujinti nepavyko; bandykite atnaujinti sesiją.',
                            );
                        });
                    }}
                    submit={async (data) => {
                        const result = await api.request<{
                            recoveryCodes: string[];
                        }>(
                            '/api/auth/two-factor/enable',
                            json('POST', { code: data.get('code') }),
                        );
                        setRecovery(result.recoveryCodes);
                    }}
                >
                    <p>
                        Programėlėje pasirinkite rankinį paskyros pridėjimą:
                        „Laikina letena“, {user.email}.
                    </p>
                    <p className="hint">
                        Šios paslapties nerodykite ekranvaizdžiuose ir
                        nesiųskite pokalbyje.
                    </p>
                    <label>
                        Programėlės paslaptis
                        <input
                            readOnly
                            value={setup.secret}
                            className="secret"
                            autoComplete="off"
                        />
                    </label>
                    <p>
                        {setup.algorithm} · {setup.digits} skaitmenys ·{' '}
                        {setup.period} sekundžių
                    </p>
                    <label>
                        Programėlės kodas
                        <input
                            name="code"
                            required
                            inputMode="numeric"
                            autoComplete="one-time-code"
                            pattern="[0-9]{6}"
                            maxLength={6}
                        />
                    </label>
                    <p className="hint">
                        Įjungus kitos paskyros sesijos bus atšauktos.
                    </p>
                </MutationForm>
            )}
            {recovery && (
                <Modal
                    title="Išsaugokite atsarginius kodus"
                    onClose={() => setRecovery(null)}
                >
                    <div className="dialog-body">
                        <p>
                            Kodai parodomi tik dabar. Kiekvienas galioja vieną
                            kartą. Saugokite juos privačiai; nefotografuokite
                            atsiskaitymo įrodymams.
                        </p>
                        <label>
                            Atsarginiai kodai
                            <textarea
                                aria-label="Atsarginiai kodai"
                                rows={10}
                                readOnly
                                value={recovery.join('\n')}
                                className="secret"
                            />
                        </label>
                    </div>
                    <footer className="dialog-actions">
                        <button
                            onClick={() => {
                                setRecovery(null);
                                notice('2FA įjungtas.');
                            }}
                        >
                            Išsaugojau, uždaryti
                        </button>
                    </footer>
                </Modal>
            )}
            {disable && (
                <MutationForm
                    title="Išjungti 2FA"
                    action="Išjungti"
                    onClose={() => setDisable(false)}
                    onSuccess={() => {
                        setDisable(false);
                        notice('2FA išjungtas.');
                        void api
                            .loadProfile()
                            .catch(() =>
                                setError(
                                    'Profilio atnaujinti nepavyko. Atnaujinkite sesiją.',
                                ),
                            );
                    }}
                    submit={(data) =>
                        api.request(
                            '/api/auth/two-factor/disable',
                            json('POST', {
                                password: data.get('password'),
                                [proof]: data.get('proof'),
                            }),
                        )
                    }
                >
                    <label>
                        Slaptažodis
                        <input
                            name="password"
                            type="password"
                            autoComplete="current-password"
                            required
                            maxLength={200}
                        />
                    </label>
                    <label>
                        Patvirtinimo būdas
                        <select
                            value={proof}
                            onChange={(event) => setProof(event.target.value)}
                        >
                            <option value="twoFactorCode">
                                Programėlės kodas
                            </option>
                            <option value="recoveryCode">
                                Atsarginis kodas
                            </option>
                        </select>
                    </label>
                    <label>
                        {proof === 'twoFactorCode'
                            ? 'Programėlės kodas'
                            : 'Atsarginis kodas'}
                        <input
                            key={proof}
                            name="proof"
                            required
                            autoComplete="one-time-code"
                            pattern={
                                proof === 'twoFactorCode'
                                    ? '[0-9]{6}'
                                    : '[A-Za-z2-7]{5}-?[A-Za-z2-7]{5}'
                            }
                            maxLength={proof === 'twoFactorCode' ? 6 : 11}
                        />
                    </label>
                </MutationForm>
            )}
        </>
    );
}
