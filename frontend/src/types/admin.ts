import type { UserRoleName } from './auth';

export interface RoleResponse {
  roleId: number;
  roleName: UserRoleName;
  description: string | null;
}

export interface UserResponse {
  userId: number;
  username: string;
  fullName: string;
  roleId: number;
  roleName: UserRoleName;
  isActive: boolean;
  createdAt: string;
}

export interface CreateUserRequest {
  username: string;
  fullName: string;
  roleId: number;
  password: string;
}

export interface UpdateUserRequest {
  username: string;
  fullName: string;
  roleId: number;
}

export interface SystemSettingsResponse {
  settingId: number;
  vatRate: number;
  nearExpiryDays: number;
  maxCashierDiscount: number;
  receiptHeader: string | null;
  updatedBy: number | null;
  updatedByName: string | null;
  updatedAt: string;
}

export interface UpdateSystemSettingsRequest {
  vatRate: number;
  nearExpiryDays: number;
  maxCashierDiscount: number;
  receiptHeader: string | null;
}

export interface AuditLogItemResponse {
  auditLogId: number;
  userId: number | null;
  username: string | null;
  userFullName: string | null;
  actionType: string;
  tableName: string;
  recordId: string | null;
  oldValue: string | null;
  newValue: string | null;
  actionDate: string;
}

export interface PagedAuditLogsResponse {
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  items: AuditLogItemResponse[];
}
