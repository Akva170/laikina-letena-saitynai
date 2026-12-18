import {
    createContext,
    useContext,
    useEffect,
    useReducer,
    useState,
    useSyncExternalStore,
} from 'react';
import { api, errorMessage } from './api/client';

export const NoticeContext = createContext<(message: string) => void>(() => {});
export const useNotice = () => useContext(NoticeContext);
export const useUser = () => useSyncExternalStore(api.subscribe, api.getUser);

export function useResource<T>(path: string | null, authenticated = false) {
    const [revision, reload] = useReducer((n: number) => n + 1, 0);
    const [state, setState] = useState<{
        data: T | null;
        error: string;
        loading: boolean;
    }>({ data: null, error: '', loading: true });
    const user = useUser();
    useEffect(() => {
        const controller = new AbortController();
        setState({ data: null, error: '', loading: !!path });
        if (path)
            void api
                .request<T>(path, { signal: controller.signal }, authenticated)
                .then(
                    (data) => {
                        if (!controller.signal.aborted)
                            setState({ data, error: '', loading: false });
                    },
                    (error: unknown) => {
                        if (!controller.signal.aborted)
                            setState({
                                data: null,
                                error: errorMessage(error),
                                loading: false,
                            });
                    },
                );
        return () => controller.abort();
    }, [path, authenticated, revision, user]);
    return { ...state, reload };
}
