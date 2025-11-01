import { Employee, Lease, LoginResponse, OfferResponse } from '../types';

const API_BASE = import.meta.env.VITE_API_BASE ?? 'http://localhost:8081';

interface RequestOptions extends RequestInit {
  token?: string | null;
  parseJson?: boolean;
}

async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const { token, parseJson = true, headers, ...rest } = options;
  const response = await fetch(`${API_BASE}${path}`, {
    ...rest,
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...headers,
    },
  });

  if (!response.ok) {
    const detail = await safeParse(response);
    throw new Error(detail ?? `Request failed with status ${response.status}`);
  }

  if (!parseJson) {
    return undefined as T;
  }

  return (await response.json()) as T;
}

async function safeParse(response: Response): Promise<string | null> {
  try {
    const payload = await response.json();
    if (payload?.detail) {
      return Array.isArray(payload.detail) ? payload.detail.join(', ') : String(payload.detail);
    }
    return JSON.stringify(payload);
  } catch (error) {
    return null;
  }
}

export const api = {
  login: (username: string, password: string) =>
    request<LoginResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ username, password })
    }),

  getEmployees: (token: string) =>
    request<Employee[]>('/api/employees', { token }),

  upsertEmployee: (token: string, body: Partial<Employee> & { id?: number }) => {
    if (body.id) {
      return request<Employee>(`/api/employees/${body.id}`, {
        method: 'PUT',
        token,
        body: JSON.stringify(body)
      });
    }
    return request<Employee>('/api/employees', {
      method: 'POST',
      token,
      body: JSON.stringify(body)
    });
  },

  deleteEmployee: (token: string, id: number) =>
    request<void>(`/api/employees/${id}`, {
      method: 'DELETE',
      token,
      parseJson: false
    }),

  getLeases: (token: string) =>
    request<Lease[]>('/api/leases', { token }),

  createOffer: (token: string, payload: { employeeId: number; bikeModel: string; durationMonths: number }) =>
    request<OfferResponse>('/api/leases/offers', {
      method: 'POST',
      token,
      body: JSON.stringify(payload)
    }),

  approveOffer: (token: string, offerId: string) =>
    request<Lease>('/api/leases/approve', {
      method: 'POST',
      token,
      body: JSON.stringify({ offerId })
    }),

  cancelLease: (token: string, leaseId: string) =>
    request<Lease>('/api/leases/cancel', {
      method: 'POST',
      token,
      body: JSON.stringify({ leaseId })
    }),

  runSync: (token: string) =>
    request<{ status: string; leases: number }>('/api/sync/run', {
      method: 'POST',
      token
    })
};
