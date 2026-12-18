import { useCallback, useEffect, useState } from 'react';
import type { ReactNode } from 'react';
import {
    Link,
    NavLink,
    Navigate,
    Route,
    Routes,
    useLocation,
} from 'react-router-dom';
import { Restricted } from './components/Common';
import { Icon } from './components/Icon';
import { NoticeContext, useUser } from './hooks';
import { AccountPage } from './pages/AccountPage';
import { AnimalPage, AnimalsPage } from './pages/AnimalsPage';
import { ApplicationPage, ApplicationsPage } from './pages/ApplicationsPage';
import { AuthPage } from './pages/AuthPage';
import { ShelterPage, SheltersPage } from './pages/SheltersPage';
import { UsersPage } from './pages/UsersPage';

function Guard({
    children,
    admin = false,
}: {
    children: ReactNode;
    admin?: boolean;
}) {
    const user = useUser();
    return !user || (admin && user.role !== 'administrator') ? (
        <Restricted admin={admin} />
    ) : (
        children
    );
}
export default function App() {
    const user = useUser();
    const location = useLocation();
    const [menu, setMenu] = useState(false);
    const [message, setMessage] = useState('');
    const notify = useCallback((message: string) => setMessage(message), []);
    useEffect(() => {
        if (!message) return;
        const timer = setTimeout(() => setMessage(''), 8000);
        return () => clearTimeout(timer);
    }, [message]);
    useEffect(() => {
        document.getElementById('main')?.focus();
        document.title = `${location.pathname.startsWith('/shelters') ? 'Prieglaudos' : location.pathname.startsWith('/applications') ? 'Paraiškos' : location.pathname === '/login' ? 'Prisijungti' : location.pathname === '/register' ? 'Registruotis' : location.pathname === '/account' ? 'Paskyra' : location.pathname === '/users' ? 'Naudotojai' : 'Gyvūnai'} | Laikina letena`;
    }, [location.pathname]);
    const links = [
        { to: '/animals', name: 'Gyvūnai', icon: 'paw' },
        { to: '/shelters', name: 'Prieglaudos', icon: 'home' },
        { to: '/applications', name: 'Paraiškos', icon: 'list' },
        ...(user?.role === 'administrator'
            ? [{ to: '/users', name: 'Naudotojai', icon: 'user' }]
            : []),
    ];
    return (
        <NoticeContext.Provider value={notify}>
            <a className="skip-link" href="#main">
                Pereiti prie turinio
            </a>
            <header className="site-header">
                <div className="header-inner">
                    <Link
                        to="/animals"
                        className="brand"
                        onClick={() => setMenu(false)}
                    >
                        <Icon name="paw" />
                        <span>laikina letena</span>
                    </Link>
                    <button
                        className="menu-toggle icon-button"
                        aria-label={menu ? 'Uždaryti meniu' : 'Atverti meniu'}
                        aria-expanded={menu}
                        aria-controls="main-nav"
                        onClick={() => setMenu(!menu)}
                    >
                        <Icon name={menu ? 'close' : 'menu'} />
                    </button>
                    <nav
                        id="main-nav"
                        className={menu ? 'main-nav open' : 'main-nav'}
                        aria-label="Pagrindinis meniu"
                        onKeyDown={(event) => {
                            if (event.key === 'Escape') {
                                setMenu(false);
                                document
                                    .querySelector<HTMLButtonElement>(
                                        '.menu-toggle',
                                    )
                                    ?.focus();
                            }
                        }}
                    >
                        {links.map((link) => (
                            <NavLink
                                key={link.to}
                                to={link.to}
                                onClick={() => setMenu(false)}
                            >
                                <Icon name={link.icon} />
                                {link.name}
                            </NavLink>
                        ))}
                        <NavLink
                            className="account-link"
                            to={user ? '/account' : '/login'}
                            onClick={() => setMenu(false)}
                        >
                            <Icon name="user" />
                            {user ? 'Paskyra' : 'Prisijungti'}
                        </NavLink>
                    </nav>
                </div>
            </header>
            <main id="main" tabIndex={-1}>
                <Routes>
                    <Route
                        path="/"
                        element={<Navigate to="/animals" replace />}
                    />
                    <Route path="/animals" element={<AnimalsPage />} />
                    <Route path="/animals/:id" element={<AnimalPage />} />
                    <Route path="/shelters" element={<SheltersPage />} />
                    <Route path="/shelters/:id" element={<ShelterPage />} />
                    <Route
                        path="/applications"
                        element={
                            <Guard>
                                <ApplicationsPage />
                            </Guard>
                        }
                    />
                    <Route
                        path="/applications/:id"
                        element={
                            <Guard>
                                <ApplicationPage />
                            </Guard>
                        }
                    />
                    <Route
                        path="/shelters/:shelterId/animals/:animalId/applications"
                        element={
                            <Guard>
                                <ApplicationsPage />
                            </Guard>
                        }
                    />
                    <Route
                        path="/shelters/:shelterId/animals/:animalId/applications/:id"
                        element={
                            <Guard>
                                <ApplicationPage />
                            </Guard>
                        }
                    />
                    <Route path="/login" element={<AuthPage key="login" />} />
                    <Route
                        path="/register"
                        element={<AuthPage key="register" register />}
                    />
                    <Route
                        path="/account"
                        element={
                            <Guard>
                                <AccountPage />
                            </Guard>
                        }
                    />
                    <Route
                        path="/users"
                        element={
                            <Guard admin>
                                <UsersPage />
                            </Guard>
                        }
                    />
                    <Route
                        path="*"
                        element={
                            <div className="state">
                                <h1>Puslapis nerastas</h1>
                                <Link to="/animals">
                                    Grįžti į gyvūnų katalogą
                                </Link>
                            </div>
                        }
                    />
                </Routes>
            </main>
            <footer className="site-footer">
                <div>
                    <Link to="/animals" className="brand">
                        laikina letena
                    </Link>
                    <p>Gyvūnai ir laikinos globos paraiškos</p>
                </div>
                <nav aria-label="Poraštės meniu">
                    <Link to="/animals">Gyvūnai</Link>
                    <Link to="/shelters">Prieglaudos</Link>
                    <Link to={user ? '/account' : '/login'}>Paskyra</Link>
                </nav>
                <small>SAITYNAI · Mokomasis projektas</small>
            </footer>
            <div
                className="notification-area"
                aria-live="polite"
                aria-atomic="true"
            >
                {message && (
                    <div className="notification">
                        <span>{message}</span>
                        <button
                            className="icon-button"
                            aria-label="Uždaryti pranešimą"
                            onClick={() => setMessage('')}
                        >
                            <Icon name="close" />
                        </button>
                    </div>
                )}
            </div>
        </NoticeContext.Provider>
    );
}
