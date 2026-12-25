export type UserRoleName = 'Administrator' | 'Pharmacist' | 'Cashier';

export interface LoginRequest {
  username: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  tokenType: string;
  expiresAtUtc: string;
  userId: number;
  username: string;
  fullName: string;
  role: UserRoleName;
}

export interface CurrentUserResponse {
  userId: number;
  username: string;
  fullName: string;
  roleId: number;
  role: UserRoleName;
  isActive: boolean;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface AuthSession {
  accessToken: string;
  expiresAtUtc: string;
  userId: number;
  username: string;
  fullName: string;
  role: UserRoleName;
}

export function homeRouteForRole(role: UserRoleName): string {
  switch (role) {
    case 'Administrator':
      return '/dashboard';
    case 'Pharmacist':
      return '/pharmacist';
    case 'Cashier':
      return '/pos';
  }
}
