export function listQuery(params: URLSearchParams) {
    const query = new URLSearchParams(params);
    if (!query.has('pageSize')) query.set('pageSize', '6');
    return query.toString();
}
