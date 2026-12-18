export function Icon({
    name,
    className = '',
}: {
    name: string;
    className?: string;
}) {
    const paths: Record<string, string> = {
        home: 'm3 11 9-8 9 8M5 10v11h14V10M10 21v-7h4v7',
        list: 'M6 3h12v18H6zM9 8h6M9 12h6M9 16h4',
        user: 'M8 7a4 4 0 1 0 8 0 4 4 0 1 0-8 0M3 22c0-11 18-11 18 0',
        menu: 'M3 5h18M3 12h18M3 19h18',
        close: 'm5 5 14 14M19 5 5 19',
        paw: 'M5 14c-3-7 6-8 4-2M11 7c-4-7 5-9 5-2M18 10c1-8 8-3 3 2M8 16c3-5 8-5 11 1 5 9-17 8-11-1Z',
    };
    return (
        <svg
            className={`icon ${className}`}
            width="22"
            height="22"
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            strokeWidth="1.7"
            strokeLinecap="round"
            strokeLinejoin="round"
            aria-hidden="true"
        >
            <path d={paths[name] ?? paths.paw} />
        </svg>
    );
}
