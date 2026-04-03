/**
 * Society Management API - TypeScript Types
 * Auto-generated types for frontend integration
 * 
 * Usage:
 * Copy this file to your frontend project's types folder
 * Import types as needed: import { AuthResponse, User } from '@/types/api';
 */

// ============================================
// AUTHENTICATION TYPES
// ============================================

export interface RequestOtpRequest {
  mobile?: string;
  email?: string;
  societyId?: string;
  purpose: 'LOGIN' | 'REGISTRATION' | 'FORGOT_PASSWORD';
}

export interface OtpResponse {
  success: boolean;
  message: string;
  remainingAttempts?: number;
  cooldownUntil?: string;
  lockoutUntil?: string;
  isLockedOut: boolean;
  requestId?: string;
}

export interface VerifyOtpRequest {
  mobile: string;
  societyId?: string;
  otp: string;
  fullName?: string;
  email?: string;
  deviceType?: 'WEB' | 'MOBILE_ANDROID' | 'MOBILE_IOS';
}

export interface LoginRequest {
  username: string;
  password: string;
  societyId?: string;
  deviceType?: 'WEB' | 'MOBILE_ANDROID' | 'MOBILE_IOS';
}

export interface AuthResponse {
  success: boolean;
  token?: string;
  refreshToken?: string;
  user?: UserInfo;
  message?: string;
  remainingAttempts?: number;
  lockoutUntil?: string;
  isLockedOut: boolean;
}

export interface UserInfo {
  userId: string;
  fullName?: string;
  mobile?: string;
  email?: string;
  societyId?: string;
  societyName?: string;
  roles: string[];
}

export interface RefreshTokenRequest {
  refreshToken: string;
  deviceType?: string;
}

export interface LogoutRequest {
  refreshToken?: string;
  logoutFromAllDevices: boolean;
}

export interface LogoutResponse {
  success: boolean;
  message: string;
  tokensRevoked: number;
  activeSessions?: ActiveSession[];
}

export interface ActiveSession {
  deviceType: string;
  ipAddress?: string;
  userAgent?: string;
  createdAt: string;
  lastUsed: string;
  isCurrent: boolean;
}

// ============================================
// USER TYPES
// ============================================

export interface User {
  userId: string;
  societyId?: string;
  fullName?: string;
  mobile?: string;
  email?: string;
  profilePhotoUrl?: string;
  username?: string;
  status: number;
  createdAt: string;
  roles: string[];
  unitMemberships?: UnitMembership[];
}

export interface CreateUserRequest {
  societyId: string;
  fullName: string;
  mobile: string;
  email?: string;
  roleIds?: number[];
}

export interface UpdateUserRequest {
  fullName?: string;
  email?: string;
  status?: number;
}

export interface UserSearchParams {
  societyId?: string;
  searchTerm?: string;
  role?: string;
  status?: number;
  page?: number;
  pageSize?: number;
  sortBy?: string;
  sortDirection?: 'asc' | 'desc';
}

// ============================================
// ROLE & PERMISSION TYPES
// ============================================

export interface Role {
  roleId: number;
  name: string;
  description?: string;
  isSystemRole: boolean;
  societyId?: string;
  societyName?: string;
  permissions: string[];
  createdAt: string;
  updatedAt?: string;
  userCount: number;
}

export interface CreateRoleRequest {
  name: string;
  description?: string;
  societyId?: string;
  permissions: string[];
}

export interface Permission {
  key: string;
  name: string;
  description: string;
  category: string;
}

export interface PermissionCategory {
  category: string;
  displayName: string;
  permissions: Permission[];
}

// ============================================
// SOCIETY TYPES
// ============================================

export interface Society {
  societyId: string;
  name: string;
  registrationNumber?: string;
  address?: string;
  city?: string;
  state?: string;
  pinCode?: string;
  country?: string;
  contactEmail?: string;
  contactPhone?: string;
  contactPersonName?: string;
  gstNumber?: string;
  panNumber?: string;
  totalBuildings?: number;
  totalUnits?: number;
  isActive: boolean;
  createdAt: string;
}

export interface CreateSocietyRequest {
  name: string;
  registrationNumber?: string;
  address?: string;
  city?: string;
  state?: string;
  pinCode?: string;
  contactEmail?: string;
  contactPhone?: string;
}

// ============================================
// BUILDING & UNIT TYPES
// ============================================

export interface Building {
  buildingId: string;
  societyId: string;
  name: string;
  buildingNumber?: string;
  description?: string;
  totalFloors: number;
  totalWings: number;
  totalUnits: number;
  buildingType?: string;
  isActive: boolean;
  wings?: Wing[];
}

export interface Wing {
  wingId: string;
  buildingId: string;
  name: string;
  wingCode?: string;
  totalFloors: number;
  totalUnits: number;
  isActive: boolean;
}

export interface Unit {
  unitId: string;
  societyId: string;
  buildingId?: string;
  wingId?: string;
  unitNumber: string;
  floor: number;
  unitType?: string;
  carpetArea?: number;
  builtUpArea?: number;
  occupancyStatus: 'Vacant' | 'Occupied' | 'UnderMaintenance';
  primaryOwnerId?: string;
  currentTenantId?: string;
  occupiedSince?: string;
  monthlyRent?: number;
  bedrooms?: number;
  bathrooms?: number;
  isActive: boolean;
  primaryOwner?: User;
  currentTenant?: User;
  members?: UnitMember[];
}

export interface UnitMember {
  memberId: string;
  unitId: string;
  userId: string;
  relationType: string;
  isPrimary: boolean;
  moveInDate?: string;
  moveOutDate?: string;
  isActive: boolean;
  user?: User;
}

// ============================================
// BILLING & PAYMENT TYPES
// ============================================

export interface MaintenanceSetting {
  maintenanceSettingId: string;
  societyId: string;
  name: string;
  description?: string;
  calculationType: 'Fixed' | 'PerSqFt' | 'Slab';
  baseAmount: number;
  ratePerSqFt?: number;
  effectiveFrom: string;
  effectiveTo?: string;
  billingCycleDay: number;
  dueDayOfMonth: number;
  lateFeeType: 'None' | 'Fixed' | 'Percentage';
  lateFeeAmount?: number;
  lateFeePercentage?: number;
  gracePeriodDays: number;
  isActive: boolean;
}

export interface Bill {
  billId: string;
  societyId: string;
  unitId: string;
  amount: number;
  lateFeeAmount?: number;
  totalAmount: number;
  dueDate: string;
  status: 'Pending' | 'Paid' | 'Overdue' | 'Cancelled';
  billType: 'Maintenance' | 'Penalty' | 'Other';
  description?: string;
  billNumber?: string;
  generatedAt: string;
  paidAt?: string;
  pdfUrl?: string;
  unit?: Unit;
}

export interface Payment {
  paymentId: string;
  billId?: string;
  amount: number;
  currency: string;
  paymentMethod?: string;
  paymentStatus: string;
  gatewayName?: string;
  gatewayTransactionId?: string;
  createdAt: string;
  completedAt?: string;
}

export interface PaymentInitiateRequest {
  billIds: string[];
  paymentMethod: 'UPI' | 'NetBanking' | 'Card' | 'Wallet';
  successUrl: string;
  failureUrl: string;
  cancelUrl: string;
}

export interface PaymentInitiateResponse {
  paymentId: string;
  paymentIntentId: string;
  amount: number;
  currency: string;
  status: string;
  redirectUrl?: string;
  upiDeepLink?: string;
  qrCode?: string;
}

export interface LedgerEntry {
  ledgerId: string;
  unitId: string;
  entryType: 'Debit' | 'Credit';
  description: string;
  amount: number;
  runningBalance: number;
  mode: string;
  referenceNumber?: string;
  createdAt: string;
}

// ============================================
// COMPLAINT TYPES
// ============================================

export interface Complaint {
  complaintId: string;
  societyId: string;
  unitId?: string;
  categoryId: string;
  complaintNumber: string;
  subject: string;
  description: string;
  urgency: 'Low' | 'Medium' | 'High' | 'Critical';
  priority: number;
  status: 'Open' | 'InProgress' | 'OnHold' | 'Resolved' | 'Closed' | 'Reopened';
  subStatus?: string;
  location?: string;
  raisedBy: string;
  raisedAt: string;
  assignedTo?: string;
  assignedVendorId?: string;
  expectedResolutionDate?: string;
  resolvedAt?: string;
  rating?: number;
  feedback?: string;
  isEscalated: boolean;
  slaBreached: boolean;
  attachments?: ComplaintAttachment[];
  comments?: ComplaintComment[];
  category?: ComplaintCategory;
}

export interface ComplaintCategory {
  categoryId: string;
  name: string;
  code: string;
  description?: string;
  defaultPriority: number;
  expectedResolutionHours?: number;
}

export interface ComplaintAttachment {
  attachmentId: string;
  fileName: string;
  fileUrl: string;
  fileSize: number;
  contentType: string;
  uploadedAt: string;
}

export interface ComplaintComment {
  commentId: string;
  content: string;
  commentType: 'Public' | 'Internal';
  createdBy: string;
  createdAt: string;
  isEdited: boolean;
}

export interface CreateComplaintRequest {
  categoryId: string;
  subject: string;
  description: string;
  urgency: string;
  location?: string;
  unitId?: string;
  attachments?: File[];
}

// ============================================
// VISITOR TYPES
// ============================================

export interface Visitor {
  visitorId: string;
  societyId: string;
  unitId: string;
  passNumber: string;
  name: string;
  mobile: string;
  email?: string;
  photoUrl?: string;
  purpose: string;
  purposeDetails?: string;
  companyName?: string;
  numberOfVisitors: number;
  hasVehicle: boolean;
  vehicleType?: string;
  vehicleNumber?: string;
  entryTime: string;
  exitTime?: string;
  status: 'CheckedIn' | 'CheckedOut' | 'Denied' | 'Cancelled';
  entryGate?: string;
  exitGate?: string;
  isPreApproved: boolean;
  residentApproved?: boolean;
}

export interface VisitorCheckInRequest {
  unitId: string;
  name: string;
  mobile: string;
  purpose: string;
  purposeDetails?: string;
  companyName?: string;
  numberOfVisitors?: number;
  hasVehicle?: boolean;
  vehicleType?: string;
  vehicleNumber?: string;
  entryGate?: string;
  photo?: File;
}

export interface VisitorPreApproval {
  preApprovalId: string;
  unitId: string;
  visitorName: string;
  visitorMobile: string;
  purpose: string;
  expectedDate: string;
  expectedTimeFrom?: string;
  expectedTimeTo?: string;
  numberOfVisitors: number;
  vehicleNumber?: string;
  status: string;
  qrCode?: string;
  expiresAt: string;
}

// ============================================
// DELIVERY TYPES
// ============================================

export interface Delivery {
  deliveryId: string;
  societyId: string;
  unitId: string;
  passNumber: string;
  courierCompany?: string;
  courierPersonName?: string;
  awbNumber?: string;
  deliveryType: string;
  packageCount: number;
  status: 'Pending' | 'ReadyForPickup' | 'Collected' | 'Returned';
  entryTime: string;
  collectedAt?: string;
  collectedBy?: string;
  receivedBy?: string;
  packagePhotoUrl?: string;
}

// ============================================
// ANNOUNCEMENT TYPES
// ============================================

export interface Announcement {
  announcementId: string;
  societyId: string;
  announcementNumber: string;
  title: string;
  content: string;
  category: string;
  priority: 'Low' | 'Normal' | 'High' | 'Urgent';
  status: 'Draft' | 'Published' | 'Expired' | 'Archived';
  publishedAt?: string;
  expiresAt?: string;
  isPinned: boolean;
  viewCount: number;
  attachments?: AnnouncementAttachment[];
}

export interface AnnouncementAttachment {
  attachmentId: string;
  fileName: string;
  fileUrl: string;
  fileSize: number;
  contentType: string;
}

export interface CreateAnnouncementRequest {
  title: string;
  content: string;
  category: string;
  priority: string;
  targetAudience?: string;
  targetBuildingIds?: string[];
  expiresAt?: string;
  isPinned?: boolean;
  sendPushNotification?: boolean;
  sendEmail?: boolean;
}

// ============================================
// VENDOR TYPES
// ============================================

export interface Vendor {
  vendorId: string;
  societyId: string;
  vendorCode: string;
  name: string;
  companyName?: string;
  contactPerson?: string;
  email?: string;
  phone: string;
  address?: string;
  city?: string;
  gstNumber?: string;
  serviceCategories?: string;
  rating?: number;
  totalRatings: number;
  status: 'Active' | 'Inactive' | 'Blacklisted';
  isPreferred: boolean;
}

export interface VendorContract {
  contractId: string;
  vendorId: string;
  contractNumber: string;
  title: string;
  description?: string;
  contractType: string;
  contractValue: number;
  startDate: string;
  endDate: string;
  status: 'Active' | 'Expired' | 'Terminated';
  autoRenewal: boolean;
}

export interface WorkOrder {
  workOrderId: string;
  vendorId: string;
  complaintId?: string;
  workOrderNumber: string;
  title: string;
  description: string;
  workType: string;
  priority: string;
  status: string;
  scheduledDate?: string;
  startedAt?: string;
  completedAt?: string;
  estimatedCost?: number;
  actualCost?: number;
}

// ============================================
// EXPENSE TYPES
// ============================================

export interface ExpenseCategory {
  categoryId: string;
  societyId: string;
  parentCategoryId?: string;
  name: string;
  code: string;
  description?: string;
  categoryType: 'Expense' | 'Income';
  budgetAmount?: number;
  isActive: boolean;
}

export interface Expense {
  expenseId: string;
  societyId: string;
  categoryId: string;
  vendorId?: string;
  expenseNumber: string;
  title: string;
  description?: string;
  amount: number;
  taxAmount?: number;
  totalAmount: number;
  expenseDate: string;
  dueDate?: string;
  status: 'Pending' | 'Approved' | 'Rejected' | 'Paid';
  paymentStatus: 'Unpaid' | 'PartiallyPaid' | 'Paid';
  category?: ExpenseCategory;
  vendor?: Vendor;
}

// ============================================
// REPORT TYPES
// ============================================

export interface DashboardKpi {
  totalUnits: number;
  occupiedUnits: number;
  vacantUnits: number;
  occupancyRate: number;
  totalBillsGenerated: number;
  totalBillAmount: number;
  totalCollected: number;
  collectionRate: number;
  pendingAmount: number;
  overdueAmount: number;
  totalComplaints: number;
  openComplaints: number;
  resolvedComplaints: number;
  avgResolutionTime: number;
  totalVisitorsToday: number;
  totalDeliveriesToday: number;
}

export interface BillingReport {
  startDate: string;
  endDate: string;
  totalBills: number;
  totalAmount: number;
  paidAmount: number;
  pendingAmount: number;
  overdueAmount: number;
  collectionRate: number;
  billsByStatus: Record<string, number>;
  billsByMonth: MonthlyData[];
}

export interface MonthlyData {
  month: string;
  year: number;
  amount: number;
  count: number;
}

// ============================================
// SYNC TYPES (Mobile App)
// ============================================

export interface SyncBatchRequest {
  deviceId: string;
  deviceType: string;
  appVersion: string;
  lastSyncTimestamp?: string;
  societyId?: string;
  operations: SyncOperation[];
  mediaUploads?: SyncMediaUpload[];
}

export interface SyncOperation {
  tempId: string;
  entityType: string;
  operationType: 'Create' | 'Update' | 'Delete';
  sequenceNumber: number;
  clientTimestamp: string;
  serverId?: string;
  data: Record<string, any>;
  mediaTempIds?: string[];
}

export interface SyncMediaUpload {
  tempMediaId: string;
  operationTempId: string;
  mediaType: string;
  fieldName: string;
  fileName: string;
  contentType: string;
  base64Content: string;
}

export interface SyncBatchResponse {
  sessionId: string;
  status: 'Completed' | 'PartiallyCompleted' | 'Failed';
  serverTimestamp: string;
  results: SyncOperationResult[];
  mediaResults?: SyncMediaResult[];
  errorMessage?: string;
}

export interface SyncOperationResult {
  tempId: string;
  serverId?: string;
  status: 'Success' | 'Failed' | 'Skipped' | 'Conflict';
  errorCode?: string;
  errorMessage?: string;
}

export interface SyncMediaResult {
  tempMediaId: string;
  serverUrl?: string;
  status: 'Uploaded' | 'Failed';
  errorMessage?: string;
}

// ============================================
// COMMON TYPES
// ============================================

export interface PaginatedResponse<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface ApiResponse<T = any> {
  success: boolean;
  message?: string;
  data?: T;
  errors?: ValidationError[];
}

export interface ValidationError {
  field: string;
  message: string;
}

export interface SearchParams {
  page?: number;
  pageSize?: number;
  sortBy?: string;
  sortDirection?: 'asc' | 'desc';
  searchTerm?: string;
}

export interface DateRangeParams {
  startDate?: string;
  endDate?: string;
}

// ============================================
// CONSTANTS
// ============================================

export const ROLES = {
  SUPER_ADMIN: 'SuperAdmin',
  SOCIETY_ADMIN: 'SocietyAdmin',
  RESIDENT: 'Resident',
  SECURITY_GUARD: 'SecurityGuard',
  ACCOUNTANT: 'Accountant',
  MAINTENANCE_STAFF: 'MaintenanceStaff'
} as const;

export const COMPLAINT_STATUS = {
  OPEN: 'Open',
  IN_PROGRESS: 'InProgress',
  ON_HOLD: 'OnHold',
  RESOLVED: 'Resolved',
  CLOSED: 'Closed',
  REOPENED: 'Reopened'
} as const;

export const BILL_STATUS = {
  PENDING: 'Pending',
  PAID: 'Paid',
  OVERDUE: 'Overdue',
  CANCELLED: 'Cancelled'
} as const;

export const VISITOR_STATUS = {
  CHECKED_IN: 'CheckedIn',
  CHECKED_OUT: 'CheckedOut',
  DENIED: 'Denied',
  CANCELLED: 'Cancelled'
} as const;

export const OCCUPANCY_STATUS = {
  VACANT: 'Vacant',
  OCCUPIED: 'Occupied',
  UNDER_MAINTENANCE: 'UnderMaintenance'
} as const;

export type RoleType = typeof ROLES[keyof typeof ROLES];
export type ComplaintStatusType = typeof COMPLAINT_STATUS[keyof typeof COMPLAINT_STATUS];
export type BillStatusType = typeof BILL_STATUS[keyof typeof BILL_STATUS];
export type VisitorStatusType = typeof VISITOR_STATUS[keyof typeof VISITOR_STATUS];
export type OccupancyStatusType = typeof OCCUPANCY_STATUS[keyof typeof OCCUPANCY_STATUS];
