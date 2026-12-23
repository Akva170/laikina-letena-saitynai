import { useState } from 'react';
import type { FormEvent } from 'react';
import { Link, Navigate, useNavigate, useSearchParams } from 'react-router-dom';
import { api, errorMessage, json } from '../api/client';
import { ApiError } from '../api/session';
import { useNotice, useUser } from '../hooks';

export function AuthPage({ register = false }: { register?: boolean }) {
    const [email, setEmail] = useState('');
    const [password, setPassword] = useState('');
    const [factor, setFactor] = useState('');
    const [mode, setMode] = useState<'none' | 'code' | 'recovery'>('none');
    const [error, setError] = useState('');
    const [busy, setBusy] = useState(false);
    const [params] = useSearchParams();
    const navigate = useNavigate();
    const notice = useNotice();
    const user = useUser();
    const target = params.get('returnTo');
    const returnTo =
        target?.startsWith('/') &&
        !target.startsWith('//') &&
        !target.startsWith('/login')
            ? target
            : '/animals';
    async function submit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        if (busy) return;
        const data = new FormData(event.currentTarget);
        setBusy(true);
        setError('');
        try {
            if (register) {
                await api.request(
                    '/api/auth/register',
                    json('POST', { name: data.get('name'), email, password }),
                    false,
                );
                setPassword('');
                notice('Paskyra sukurta. Prisijunkite.');
                void navigate('/login');
            } else {
                await api.login({
                    email,
                    password,
                    ...(mode === 'code'
                        ? { twoFactorCode: factor }
                        : mode === 'recovery'
                          ? { recoveryCode: factor }
                          : {}),
                });
                setPassword('');
                setFactor('');
                notice('Sėkmingai prisijungėte.');
                void navigate(returnTo);
            }
        } catch (error) {
            if (
                error instanceof ApiError &&
                error.twoFactorRequired &&
                mode === 'none'
            )
                setMode('code');
            setError(errorMessage(error));
        } finally {
            setBusy(false);
        }
    }
    if (user) return <Navigate to={returnTo} replace />;
    return (
        <section className="auth-layout">
            <div className="auth-intro">
                <p className="eyebrow">JŪSŲ PASKYRA</p>
                <h1>{register ? 'Registruotis' : 'Prisijungti'}</h1>
                <p>
                    {register
                        ? 'Susikurkite globėjo paskyrą ir pateikite laikinos globos paraišką.'
                        : 'Tęskite globos paraiškos pildymą arba peržiūrėkite jos būseną.'}
                </p>
                <img src="/images/cat.svg" alt="Vietinė katės iliustracija" />
            </div>
            <form
                className="card auth-form"
                onSubmit={(event) => void submit(event)}
            >
                <h2>
                    {register
                        ? 'Nauja globėjo paskyra'
                        : 'Prisijungimo duomenys'}
                </h2>
                {error && (
                    <p className="error" role="alert">
                        {error}
                    </p>
                )}
                <fieldset disabled={busy}>
                    {register && (
                        <label>
                            Vardas
                            <input
                                name="name"
                                autoComplete="name"
                                required
                                minLength={2}
                                maxLength={120}
                            />
                        </label>
                    )}
                    <label>
                        El. paštas
                        <input
                            name="email"
                            type="email"
                            autoComplete="username"
                            required
                            maxLength={254}
                            value={email}
                            onChange={(event) => setEmail(event.target.value)}
                        />
                    </label>
                    <label>
                        Slaptažodis
                        <input
                            name="password"
                            type="password"
                            autoComplete={
                                register ? 'new-password' : 'current-password'
                            }
                            required
                            minLength={register ? 12 : 1}
                            maxLength={register ? 128 : 200}
                            value={password}
                            onChange={(event) =>
                                setPassword(event.target.value)
                            }
                        />
                    </label>
                    {register && (
                        <p className="hint">
                            Naudokite 12–128 simbolių slaptažodį. Nauja paskyra
                            turi globėjo teises.
                        </p>
                    )}
                    {!register && mode !== 'none' && (
                        <>
                            <p className="hint">
                                Paskyrai įjungtas dviejų veiksnių
                                autentifikavimas.
                            </p>
                            <label>
                                {mode === 'code'
                                    ? 'Programėlės kodas'
                                    : 'Atsarginis kodas'}
                                <input
                                    key={mode}
                                    name="factor"
                                    autoComplete="one-time-code"
                                    inputMode={
                                        mode === 'code' ? 'numeric' : 'text'
                                    }
                                    required
                                    pattern={
                                        mode === 'code'
                                            ? '[0-9]{6}'
                                            : '[A-Za-z2-7]{5}-?[A-Za-z2-7]{5}'
                                    }
                                    maxLength={mode === 'code' ? 6 : 11}
                                    value={factor}
                                    onChange={(event) =>
                                        setFactor(event.target.value)
                                    }
                                />
                            </label>
                            <button
                                className="text-button"
                                type="button"
                                onClick={() => {
                                    setMode(
                                        mode === 'code' ? 'recovery' : 'code',
                                    );
                                    setFactor('');
                                    setError('');
                                }}
                            >
                                {mode === 'code'
                                    ? 'Naudoti atsarginį kodą'
                                    : 'Naudoti programėlės kodą'}
                            </button>
                        </>
                    )}
                    <button className="full-width" disabled={busy}>
                        {busy
                            ? 'Vykdoma…'
                            : register
                              ? 'Sukurti paskyrą'
                              : 'Prisijungti'}
                    </button>
                </fieldset>
                <p>
                    {register ? 'Jau turite paskyrą?' : 'Neturite paskyros?'}{' '}
                    <Link to={register ? '/login' : '/register'}>
                        {register ? 'Prisijungti' : 'Registruotis'}
                    </Link>
                </p>
            </form>
        </section>
    );
}
