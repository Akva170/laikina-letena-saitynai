export type Role = 'administrator' | 'shelterStaff' | 'caregiver';
export type Status =
    'pending' | 'approved' | 'rejected' | 'cancelled' | 'completed';
export interface User {
    id: number;
    name: string;
    email: string;
    role: Role;
    shelterId: number | null;
    twoFactorEnabled: boolean;
}
export interface Shelter {
    id: number;
    name: string;
    description: string;
    city: string;
    address: string;
    email: string;
    phone: string;
}
export interface Animal {
    id: number;
    shelterId: number;
    name: string;
    species: string;
    sex: string;
    birthDate: string | null;
    description: string;
    photoUrl: string | null;
    acceptingApplications: boolean;
    shelter: { id: number; name: string; city: string };
}
export interface Application {
    id: number;
    animalId: number;
    applicantId: number;
    startDate: string;
    endDate: string;
    phone: string;
    conditions: string;
    status: Status;
    decisionNote: string | null;
}
export interface Page<T> {
    items: T[];
    page: number;
    pageSize: number;
    totalCount: number;
    totalPages: number;
    links: Record<string, string>;
}
export interface Tokens {
    accessToken: string;
    expiresAt: string;
    refreshToken: string;
    refreshTokenExpiresAt: string;
}
export interface Setup {
    secret: string;
    otpauthUri: string;
    algorithm: string;
    digits: number;
    period: number;
}
