# 🚀 Society Management API - Frontend Integration Guide

## 📋 Table of Contents
1. [API Base URL Configuration](#api-base-url-configuration)
2. [Authentication Flow](#authentication-flow)
3. [Role-Based Access Control (RBAC)](#role-based-access-control-rbac)
4. [Complete API Endpoints Reference](#complete-api-endpoints-reference)
5. [Feature Modules & Task List](#feature-modules--task-list)
6. [Common Response Formats](#common-response-formats)
7. [Error Handling](#error-handling)

---

## 🔗 API Base URL Configuration

### Development
```
http://localhost:5000
https://localhost:5001 (HTTPS)
```

### Production
```
https://api.yourdomain.com
```

### Environment Configuration (Frontend)
```typescript
// config/api.ts
const API_CONFIG = {
  development: 'http://localhost:5000/api',
  staging: 'https://staging-api.yourdomain.com/api',
  production: 'https://api.yourdomain.com/api'
};

export const API_BASE_URL = API_CONFIG[process.env.NODE_ENV || 'development'];
```

---

## 🔐 Authentication Flow

### Overview
The API supports two authentication methods:
1. **OTP-based Authentication** (Primary - for residents/users)
2. **Username/Password Authentication** (For admin users)

All authenticated requests require: `Authorization: Bearer <access_token>`

### Token Details
- **Access Token**: JWT, expires in 60 minutes
- **Refresh Token**: Secure random token, expires in 7 days
- **Token Rotation**: New refresh token issued on each refresh

---

### 1️⃣ Request OTP

**Endpoint:** `POST /api/Auth/request-otp`

**Request:**
```json
{
  "mobile": "9876543210",
  "email": null,
  "societyId": null,
  "purpose": "LOGIN"
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `mobile` | string | Yes* | 10-digit mobile number |
| `email` | string | Yes* | Email address (alternative to mobile) |
| `societyId` | guid | No | Society ID for multi-society apps |
| `purpose` | string | Yes | `LOGIN`, `REGISTRATION`, `FORGOT_PASSWORD` |

*Either `mobile` or `email` is required

**Success Response (200):**
```json
{
  "success": true,
  "message": "OTP sent successfully",
  "remainingAttempts": 5,
  "cooldownUntil": null,
  "lockoutUntil": null,
  "isLockedOut": false,
  "requestId": "otp_req_abc123"
}
```

**Error Response (400):**
```json
{
  "success": false,
  "message": "Too many OTP requests. Please wait.",
  "remainingAttempts": 0,
  "cooldownUntil": "2024-01-15T10:35:00Z",
  "isLockedOut": true,
  "lockoutUntil": "2024-01-15T10:40:00Z"
}
```

---

### 2️⃣ Verify OTP & Login

**Endpoint:** `POST /api/Auth/verify-otp`

**Request:**
```json
{
  "mobile": "9876543210",
  "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "otp": "123456",
  "fullName": "John Doe",
  "email": "john@example.com",
  "deviceType": "MOBILE_ANDROID"
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `mobile` | string | Yes | Mobile number |
| `societyId` | guid | No | Society ID |
| `otp` | string | Yes | 6-digit OTP |
| `fullName` | string | No | For registration/profile completion |
| `email` | string | No | For registration/profile completion |
| `deviceType` | string | No | `WEB`, `MOBILE_ANDROID`, `MOBILE_IOS` |

**Success Response (200):**
```json
{
  "success": true,
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "d4f8e2a1-b3c5-4d67-8e90-1a2b3c4d5e6f",
  "user": {
    "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "fullName": "John Doe",
    "mobile": "9876543210",
    "email": "john@example.com",
    "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "societyName": "Green Valley Society",
    "roles": ["Resident", "SocietyAdmin"]
  },
  "message": "Login successful"
}
```

**Error Response (400):**
```json
{
  "success": false,
  "message": "Invalid OTP",
  "remainingAttempts": 2,
  "isLockedOut": false,
  "lockoutUntil": null
}
```

---

### 3️⃣ Username/Password Login (Admin)

**Endpoint:** `POST /api/Auth/login`

**Request:**
```json
{
  "username": "admin@society.com",
  "password": "SecureP@ssw0rd!",
  "societyId": null,
  "deviceType": "WEB"
}
```

**Response:** Same as Verify OTP response

---

### 4️⃣ Refresh Token

**Endpoint:** `POST /api/Auth/refresh`

**Request:**
```json
{
  "refreshToken": "d4f8e2a1-b3c5-4d67-8e90-1a2b3c4d5e6f",
  "deviceType": "WEB"
}
```

**Success Response (200):**
```json
{
  "success": true,
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "new-refresh-token-uuid",
  "user": {
    "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "fullName": "John Doe",
    "roles": ["Resident"]
  },
  "message": "Token refreshed successfully"
}
```

---

### 5️⃣ Logout

**Endpoint:** `POST /api/Auth/logout`

**Headers:** `Authorization: Bearer <access_token>`

**Request:**
```json
{
  "refreshToken": "d4f8e2a1-b3c5-4d67-8e90-1a2b3c4d5e6f",
  "logoutFromAllDevices": false
}
```

| Field | Type | Description |
|-------|------|-------------|
| `refreshToken` | string | Token to revoke (for single device) |
| `logoutFromAllDevices` | boolean | `true` = logout from all devices |

**Response (200):**
```json
{
  "success": true,
  "message": "Logged out successfully",
  "tokensRevoked": 1,
  "activeSessions": null
}
```

---

### 📱 Axios Interceptor Example

```typescript
// services/api.ts
import axios from 'axios';

const api = axios.create({
  baseURL: 'http://localhost:5000/api',
  headers: {
    'Content-Type': 'application/json'
  }
});

// Request interceptor - Add token
api.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem('accessToken');
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => Promise.reject(error)
);

// Response interceptor - Handle 401 & refresh token
api.interceptors.response.use(
  (response) => response,
  async (error) => {
    const originalRequest = error.config;
    
    if (error.response?.status === 401 && !originalRequest._retry) {
      originalRequest._retry = true;
      
      try {
        const refreshToken = localStorage.getItem('refreshToken');
        const response = await axios.post('/api/Auth/refresh', { refreshToken });
        
        const { token, refreshToken: newRefreshToken } = response.data;
        localStorage.setItem('accessToken', token);
        localStorage.setItem('refreshToken', newRefreshToken);
        
        originalRequest.headers.Authorization = `Bearer ${token}`;
        return api(originalRequest);
      } catch (refreshError) {
        // Refresh failed - redirect to login
        localStorage.removeItem('accessToken');
        localStorage.removeItem('refreshToken');
        window.location.href = '/login';
        return Promise.reject(refreshError);
      }
    }
    
    return Promise.reject(error);
  }
);

export default api;
```

---

## 👥 Role-Based Access Control (RBAC)

### System Roles

| Role | Description | Scope |
|------|-------------|-------|
| `SuperAdmin` | Full system access | Global |
| `SocietyAdmin` | Full society management | Society |
| `Resident` | Basic resident access | Unit |
| `SecurityGuard` | Visitor/delivery management | Society |
| `Accountant` | Financial management | Society |
| `MaintenanceStaff` | Complaint handling | Society |

### Role Permissions

#### SuperAdmin
```
all (full access to everything)
```

#### SocietyAdmin
```
manage_society, manage_users, manage_bills, manage_payments,
manage_complaints, manage_visitors, manage_vendors, 
manage_announcements, view_reports
```

#### Resident
```
view_own_bills, make_payment, raise_complaint, view_announcements,
book_amenities, pre_approve_visitors
```

#### SecurityGuard
```
manage_visitors, manage_deliveries, view_pre_approvals
```

#### Accountant
```
manage_bills, manage_payments, view_ledger, manage_expenses,
view_financial_reports
```

#### MaintenanceStaff
```
view_complaints, update_complaint_status, manage_work_orders
```

### Checking Roles in Frontend

```typescript
// hooks/useAuth.ts
import { useContext } from 'react';
import { AuthContext } from '../context/AuthContext';

export const useAuth = () => {
  const { user } = useContext(AuthContext);
  
  const hasRole = (role: string) => user?.roles?.includes(role) ?? false;
  
  const hasAnyRole = (roles: string[]) => 
    roles.some(role => user?.roles?.includes(role));
  
  const isAdmin = () => hasAnyRole(['SuperAdmin', 'SocietyAdmin']);
  
  const isSuperAdmin = () => hasRole('SuperAdmin');
  
  return { user, hasRole, hasAnyRole, isAdmin, isSuperAdmin };
};

// Usage in component
const { hasRole, isAdmin } = useAuth();

if (hasRole('SocietyAdmin')) {
  // Show admin features
}
```

### Protected Routes Example

```tsx
// components/ProtectedRoute.tsx
import { Navigate } from 'react-router-dom';
import { useAuth } from '../hooks/useAuth';

interface ProtectedRouteProps {
  children: React.ReactNode;
  roles?: string[];
}

export const ProtectedRoute: React.FC<ProtectedRouteProps> = ({ children, roles }) => {
  const { user, hasAnyRole } = useAuth();
  
  if (!user) {
    return <Navigate to="/login" />;
  }
  
  if (roles && !hasAnyRole(roles)) {
    return <Navigate to="/unauthorized" />;
  }
  
  return <>{children}</>;
};

// App.tsx routes
<Route 
  path="/admin/users" 
  element={
    <ProtectedRoute roles={['SuperAdmin', 'SocietyAdmin']}>
      <UsersPage />
    </ProtectedRoute>
  } 
/>
```

---

## 📚 Complete API Endpoints Reference

### Authentication
| Method | Endpoint | Description | Auth |
|--------|----------|-------------|------|
| POST | `/api/Auth/request-otp` | Request OTP | ❌ |
| POST | `/api/Auth/send-otp` | Send OTP (legacy) | ❌ |
| POST | `/api/Auth/verify-otp` | Verify OTP & Login | ❌ |
| POST | `/api/Auth/login` | Username/Password Login | ❌ |
| POST | `/api/Auth/refresh` | Refresh Token | ❌ |
| POST | `/api/Auth/logout` | Logout | ✅ |
| POST | `/api/Auth/set-password` | Set/Change Password | ✅ |
| GET | `/api/Auth/login-history` | Get Login History | ✅ |

### User Management
| Method | Endpoint | Description | Roles |
|--------|----------|-------------|-------|
| GET | `/api/Users` | List users | Admin |
| GET | `/api/Users/{id}` | Get user by ID | Admin/Owner |
| POST | `/api/Users` | Create user | Admin |
| PUT | `/api/Users/{id}` | Update user | Admin/Owner |
| DELETE | `/api/Users/{id}` | Delete user | Admin |
| GET | `/api/Users/profile` | Get own profile | Any |
| PUT | `/api/Users/profile` | Update own profile | Any |
| POST | `/api/Users/{id}/photo` | Upload profile photo | Owner |
| DELETE | `/api/Users/{id}/photo` | Delete profile photo | Owner |
| POST | `/api/Users/import` | Bulk import users | Admin |
| GET | `/api/Users/export` | Export users | Admin |

### Role Management
| Method | Endpoint | Description | Roles |
|--------|----------|-------------|-------|
| GET | `/api/Roles` | List roles | Admin |
| GET | `/api/Roles/{id}` | Get role | Admin |
| POST | `/api/Roles` | Create role | Admin |
| PUT | `/api/Roles/{id}` | Update role | Admin |
| DELETE | `/api/Roles/{id}` | Delete role | Admin |
| GET | `/api/Roles/permissions` | Get all permissions | Admin |
| POST | `/api/Users/{userId}/roles` | Assign role | Admin |
| DELETE | `/api/Users/{userId}/roles/{roleId}` | Remove role | Admin |

### Society Management
| Method | Endpoint | Description | Roles |
|--------|----------|-------------|-------|
| GET | `/api/Societies` | List societies | SuperAdmin |
| GET | `/api/Societies/{id}` | Get society | Admin |
| POST | `/api/Societies` | Create society | SuperAdmin |
| PUT | `/api/Societies/{id}` | Update society | Admin |
| DELETE | `/api/Societies/{id}` | Delete society | SuperAdmin |

### Building & Unit Management
| Method | Endpoint | Description | Roles |
|--------|----------|-------------|-------|
| GET | `/api/Buildings` | List buildings | Any |
| POST | `/api/Buildings` | Create building | Admin |
| PUT | `/api/Buildings/{id}` | Update building | Admin |
| DELETE | `/api/Buildings/{id}` | Delete building | Admin |
| GET | `/api/Buildings/{id}/wings` | Get wings | Any |
| POST | `/api/Buildings/{id}/wings` | Create wing | Admin |
| GET | `/api/Units` | List units | Any |
| GET | `/api/Units/{id}` | Get unit details | Any |
| POST | `/api/Units` | Create unit | Admin |
| PUT | `/api/Units/{id}` | Update unit | Admin |
| GET | `/api/Units/{id}/members` | Get unit members | Any |
| POST | `/api/Units/{id}/members` | Add member | Admin |
| PUT | `/api/Units/{id}/occupancy` | Update occupancy | Admin |
| POST | `/api/PropertyImport` | Bulk import | Admin |

### Billing & Payments
| Method | Endpoint | Description | Roles |
|--------|----------|-------------|-------|
| GET | `/api/Maintenance` | Get maintenance settings | Admin |
| POST | `/api/Maintenance` | Create maintenance setting | Admin |
| PUT | `/api/Maintenance/{id}` | Update setting | Admin |
| POST | `/api/BillGeneration/generate` | Generate bills | Admin |
| GET | `/api/Bills` | List bills | Any |
| GET | `/api/Bills/{id}` | Get bill details | Any |
| GET | `/api/Bills/{id}/pdf` | Download bill PDF | Any |
| POST | `/api/Payment/initiate` | Create payment | Any |
| GET | `/api/Payment/{id}` | Get payment status | Any |
| POST | `/api/Payment/{id}/confirm` | Confirm payment | System |
| GET | `/api/Ledger/unit/{unitId}` | Get unit ledger | Any |
| GET | `/api/Ledger/society/{societyId}` | Get society ledger | Admin |
| POST | `/api/OfflinePayments` | Record offline payment | Admin |
| GET | `/api/OfflinePayments` | List offline payments | Admin |
| POST | `/api/OfflinePayments/{id}/approve` | Approve payment | Admin |

### Complaints & Helpdesk
| Method | Endpoint | Description | Roles |
|--------|----------|-------------|-------|
| GET | `/api/Complaints` | List complaints | Any |
| GET | `/api/Complaints/{id}` | Get complaint | Any |
| POST | `/api/Complaints` | Create complaint | Any |
| PUT | `/api/Complaints/{id}` | Update complaint | Admin/Staff |
| POST | `/api/Complaints/{id}/assign` | Assign complaint | Admin |
| POST | `/api/Complaints/{id}/status` | Update status | Admin/Staff |
| POST | `/api/Complaints/{id}/comments` | Add comment | Any |
| POST | `/api/Complaints/{id}/feedback` | Submit feedback | Owner |
| GET | `/api/Sla` | Get SLA configs | Admin |
| POST | `/api/Sla` | Create SLA config | Admin |

### Visitor & Security
| Method | Endpoint | Description | Roles |
|--------|----------|-------------|-------|
| GET | `/api/Visitors` | List visitors | Security/Admin |
| POST | `/api/Visitors` | Log visitor entry | Security |
| PUT | `/api/Visitors/{id}/checkout` | Checkout visitor | Security |
| POST | `/api/Visitors/pre-approve` | Pre-approve visitor | Resident |
| GET | `/api/Visitors/frequent` | Get frequent visitors | Resident |
| POST | `/api/Visitors/{id}/approve` | Approve visitor | Resident |
| GET | `/api/Deliveries` | List deliveries | Security/Admin |
| POST | `/api/Deliveries` | Log delivery | Security |
| PUT | `/api/Deliveries/{id}/collect` | Mark collected | Security |

### Announcements & Notifications
| Method | Endpoint | Description | Roles |
|--------|----------|-------------|-------|
| GET | `/api/Announcements` | List announcements | Any |
| GET | `/api/Announcements/{id}` | Get announcement | Any |
| POST | `/api/Announcements` | Create announcement | Admin |
| PUT | `/api/Announcements/{id}` | Update announcement | Admin |
| POST | `/api/Announcements/{id}/publish` | Publish | Admin |
| POST | `/api/TargetedMessaging` | Send targeted message | Admin |
| POST | `/api/EmergencyAlerts` | Create emergency alert | Admin |

### Vendor Management
| Method | Endpoint | Description | Roles |
|--------|----------|-------------|-------|
| GET | `/api/Vendors` | List vendors | Admin |
| POST | `/api/Vendors` | Create vendor | Admin |
| PUT | `/api/Vendors/{id}` | Update vendor | Admin |
| GET | `/api/Vendors/{id}/contracts` | Get contracts | Admin |
| POST | `/api/Vendors/{id}/contracts` | Create contract | Admin |
| GET | `/api/Vendors/{id}/work-orders` | Get work orders | Admin |
| POST | `/api/Vendors/{id}/work-orders` | Create work order | Admin |
| POST | `/api/Vendors/{id}/rate` | Rate vendor | Any |

### Reports & Dashboard
| Method | Endpoint | Description | Roles |
|--------|----------|-------------|-------|
| GET | `/api/Dashboard/kpis` | Get dashboard KPIs | Admin |
| GET | `/api/Dashboard/charts` | Get chart data | Admin |
| GET | `/api/BillingReport` | Billing report | Admin |
| GET | `/api/FinancialReport` | Income/Expense report | Admin |
| GET | `/api/DefaulterReport` | Defaulter report | Admin |
| GET | `/api/VendorPerformanceReport` | Vendor metrics | Admin |
| GET | `/api/VisitorAnalysisReport` | Visitor analytics | Admin |

### Expense Management
| Method | Endpoint | Description | Roles |
|--------|----------|-------------|-------|
| GET | `/api/ExpenseCategories` | List categories | Admin |
| POST | `/api/ExpenseCategories` | Create category | Admin |
| GET | `/api/Expenses` | List expenses | Admin |
| POST | `/api/Expenses` | Create expense | Admin |
| PUT | `/api/Expenses/{id}` | Update expense | Admin |
| POST | `/api/Expenses/{id}/approve` | Approve expense | Admin |

### Offline Sync (Mobile App)
| Method | Endpoint | Description | Roles |
|--------|----------|-------------|-------|
| POST | `/api/Sync` | Process sync batch | Security |
| POST | `/api/Sync/device/register` | Register device | Any |
| GET | `/api/Sync/delta` | Get delta changes | Any |
| GET | `/api/Sync/conflicts` | Get conflicts | Any |
| POST | `/api/Sync/conflicts/resolve` | Resolve conflict | Any |
| POST | `/api/Sync/media/chunked/initiate` | Start chunked upload | Any |
| POST | `/api/Sync/media/chunked/upload` | Upload chunk | Any |
| POST | `/api/Sync/media/chunked/complete` | Complete upload | Any |
| GET | `/api/Sync/retries` | Get retry queue | Admin |
| GET | `/api/Sync/dead-letter` | Get dead-letter items | Admin |

### Audit & Security
| Method | Endpoint | Description | Roles |
|--------|----------|-------------|-------|
| GET | `/api/AuditLogs` | Get audit logs | Admin |
| GET | `/api/AuditLogs/{id}` | Get log details | Admin |
| GET | `/api/DataRetention/policies` | Get retention policies | Admin |
| POST | `/api/DataRetention/policies` | Create policy | Admin |

---

## 📱 Feature Modules & Task List

### 1. Authentication Module
- [ ] Login screen (OTP flow)
- [ ] Admin login (username/password)
- [ ] OTP input with timer
- [ ] Token storage & refresh
- [ ] Logout functionality
- [ ] Session management

### 2. Dashboard Module
- [ ] KPI cards (collections, occupancy, complaints)
- [ ] Collection trends chart
- [ ] Complaint status pie chart
- [ ] Recent activities feed
- [ ] Quick action buttons

### 3. User Management Module
- [ ] User list with search/filter
- [ ] Create/Edit user form
- [ ] Profile photo upload
- [ ] Role assignment
- [ ] Bulk import (Excel)
- [ ] Export to Excel

### 4. Society Setup Module
- [ ] Society details form
- [ ] Building management
- [ ] Wing management
- [ ] Unit management
- [ ] Bulk property import
- [ ] Occupancy management

### 5. Billing Module
- [ ] Maintenance settings
- [ ] Bill generation
- [ ] Bill list with filters
- [ ] Bill PDF view/download
- [ ] Payment initiation
- [ ] Payment history
- [ ] Late fee management

### 6. Complaint Module
- [ ] Complaint list with filters
- [ ] Create complaint form
- [ ] Complaint detail view
- [ ] Status updates
- [ ] Comments thread
- [ ] Assignment management
- [ ] Feedback submission
- [ ] SLA configuration

### 7. Visitor Management (Security App)
- [ ] Visitor check-in form
- [ ] Photo capture
- [ ] QR code scanner
- [ ] Pre-approval list
- [ ] Visitor history
- [ ] Checkout flow
- [ ] Delivery management

### 8. Announcement Module
- [ ] Announcement list
- [ ] Create/Edit announcement
- [ ] Rich text editor
- [ ] File attachments
- [ ] Target audience selection
- [ ] Publish workflow

### 9. Vendor Module
- [ ] Vendor list
- [ ] Vendor registration
- [ ] Contract management
- [ ] Work order management
- [ ] Rating & reviews

### 10. Reports Module
- [ ] Billing report
- [ ] Collection report
- [ ] Defaulter report
- [ ] Expense report
- [ ] Visitor analytics
- [ ] Export functionality

### 11. Settings Module
- [ ] Society settings
- [ ] Notification preferences
- [ ] SLA configuration
- [ ] Data retention policies
- [ ] Audit log viewer

---

## 📦 Common Response Formats

### Success Response
```json
{
  "success": true,
  "message": "Operation completed successfully",
  "data": { ... }
}
```

### Paginated Response
```json
{
  "items": [...],
  "totalCount": 100,
  "page": 1,
  "pageSize": 20,
  "totalPages": 5,
  "hasNextPage": true,
  "hasPreviousPage": false
}
```

### Error Response
```json
{
  "success": false,
  "message": "Error description",
  "errors": [
    {
      "field": "email",
      "message": "Invalid email format"
    }
  ]
}
```

---

## ⚠️ Error Handling

### HTTP Status Codes

| Code | Description | Action |
|------|-------------|--------|
| 200 | Success | Process response |
| 201 | Created | Process response |
| 400 | Bad Request | Show validation errors |
| 401 | Unauthorized | Refresh token or redirect to login |
| 403 | Forbidden | Show "Access Denied" message |
| 404 | Not Found | Show "Not Found" message |
| 409 | Conflict | Show conflict message |
| 422 | Validation Error | Show field-level errors |
| 429 | Too Many Requests | Show rate limit message |
| 500 | Server Error | Show generic error message |

### Error Handling Example

```typescript
// services/errorHandler.ts
import { AxiosError } from 'axios';
import { toast } from 'react-toastify';

export const handleApiError = (error: AxiosError) => {
  const status = error.response?.status;
  const data = error.response?.data as any;
  
  switch (status) {
    case 400:
    case 422:
      // Validation errors
      if (data.errors) {
        data.errors.forEach((err: any) => {
          toast.error(`${err.field}: ${err.message}`);
        });
      } else {
        toast.error(data.message || 'Invalid request');
      }
      break;
      
    case 401:
      // Handled by interceptor
      break;
      
    case 403:
      toast.error('You do not have permission to perform this action');
      break;
      
    case 404:
      toast.error('Resource not found');
      break;
      
    case 429:
      toast.error('Too many requests. Please try again later.');
      break;
      
    case 500:
      toast.error('Server error. Please try again later.');
      break;
      
    default:
      toast.error(data?.message || 'An unexpected error occurred');
  }
  
  return Promise.reject(error);
};
```

---

## 🔧 Development Setup

### Prerequisites
- Node.js 18+
- npm/yarn/pnpm

### Recommended Tech Stack
- **Framework**: React 18+ / Next.js 14+
- **State Management**: Zustand / Redux Toolkit
- **UI Library**: shadcn/ui / Ant Design / Material UI
- **Forms**: React Hook Form + Zod
- **HTTP Client**: Axios
- **Routing**: React Router v6 / Next.js App Router

### Getting Started

```bash
# Clone frontend repo
git clone <frontend-repo-url>

# Install dependencies
npm install

# Set environment variables
cp .env.example .env.local

# Update .env.local
NEXT_PUBLIC_API_URL=http://localhost:5000/api

# Start development server
npm run dev
```

---

## 📞 Support

For API questions or issues:
- Check the Swagger documentation: `http://localhost:5000/swagger`
- Review existing API documentation in `/Docs` folder
- Contact backend team

---

*Last Updated: January 2025*
*API Version: 1.0*
