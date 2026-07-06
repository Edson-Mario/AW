export interface User {
  id: number;
  nome: string;
  email: string;
  fotoPerfil?: string;
  privacidade: string;
  role: string;
  isActive?: boolean;
  publicacoesCount?: number;
  seguidoresCount?: number;
  seguindoCount?: number;
  isFollowing?: boolean;
  isRequestPending?: boolean;
}

export interface FollowRequest {
  id: number;
  solicitanteId: number;
  solicitanteNome: string;
  solicitanteFoto?: string;
  status: string;
  createdAt: string;
}

export interface AuthResponse {
  id: number;
  nome: string;
  email: string;
  fotoPerfil?: string;
  role: string;
  token: string;
}

export interface LoginRequest {
  email: string;
  senha: string;
}

export interface RegisterRequest {
  nome: string;
  email: string;
  senha: string;
  confirmarSenha: string;
  fotoPerfil?: string;
}

export interface UpdateProfileRequest {
  nome?: string;
  fotoPerfil?: string;
  privacidade?: string;
}
