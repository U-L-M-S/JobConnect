export interface Employee {
  id: number;
  externalId: string;
  firstName: string;
  lastName: string;
  department: string;
  email: string;
  hasLease: boolean;
  jobRadEmployeeId?: string | null;
}

export interface Lease {
  id: number;
  employeeId: number;
  offerId?: string | null;
  leaseId?: string | null;
  status: string;
  monthlyRate: number;
  createdAt: string;
  updatedAt: string;
}

export interface LoginResponse {
  token: string;
  username: string;
}

export interface OfferResponse {
  offerId: string;
  monthlyRate: number;
  status: string;
}
