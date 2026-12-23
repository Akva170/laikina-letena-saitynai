import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { allPages, errorMessage } from '../api/client';
import type { Shelter } from '../api/types';

export function ShelterFilter() {
    const [params] = useSearchParams();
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
        <label>
            Prieglauda
            <select
                name="shelterId"
                defaultValue={params.get('shelterId') ?? ''}
            >
                <option value="">Visos prieglaudos</option>
                {shelters.map((shelter) => (
                    <option key={shelter.id} value={shelter.id}>
                        {shelter.name}
                    </option>
                ))}
            </select>
            {error && <span className="field-error">{error}</span>}
        </label>
    );
}
export function PageSize() {
    const [params] = useSearchParams();
    return (
        <label>
            Įrašų puslapyje
            <select
                name="pageSize"
                defaultValue={params.get('pageSize') ?? '6'}
            >
                {[3, 6, 12, 24].map((n) => (
                    <option key={n}>{n}</option>
                ))}
            </select>
        </label>
    );
}
