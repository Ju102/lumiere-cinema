export interface LoginRequest {
    email: string;
    password: string;
}

export interface RegisterRequest {
    name: string;
    email: string;
    password: string;
}

export interface AuthResponse {
    token: string;
    expiresAt: string;
    name: string;
    email: string;
    role: 'admin' | 'user';
}