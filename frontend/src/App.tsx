import { FormEvent, useCallback, useEffect, useMemo, useState } from 'react';
import { api } from './lib/api';
import { Employee, Lease } from './types';
import './styles/app.css';

interface Message {
  type: 'success' | 'error';
  text: string;
}

const initialOffer = {
  bikeModel: 'Riese & Müller Roadster',
  durationMonths: 36
};

function formatStatus(status: string): string {
  return status.charAt(0).toUpperCase() + status.slice(1).toLowerCase();
}

const App = () => {
  const [token, setToken] = useState<string | null>(() => localStorage.getItem('jobconnect_token'));
  const [username, setUsername] = useState(() => localStorage.getItem('jobconnect_username') ?? 'demo');
  const [password, setPassword] = useState('demo123!');
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [leases, setLeases] = useState<Lease[]>([]);
  const [loading, setLoading] = useState(false);
  const [initializing, setInitializing] = useState(false);
  const [message, setMessage] = useState<Message | null>(null);
  const [offerTarget, setOfferTarget] = useState<Employee | null>(null);
  const [offerForm, setOfferForm] = useState({ ...initialOffer });

  useEffect(() => {
    if (!token) {
      setEmployees([]);
      setLeases([]);
      return;
    }

    setInitializing(true);
    void refreshData(token).finally(() => setInitializing(false));
  }, [token]);

  const refreshData = useCallback(
    async (authToken: string) => {
      try {
        const [employeeData, leaseData] = await Promise.all([
          api.getEmployees(authToken),
          api.getLeases(authToken)
        ]);
        setEmployees(employeeData);
        setLeases(leaseData);
      } catch (error) {
        console.error(error);
        setMessage({ type: 'error', text: error instanceof Error ? error.message : 'Failed to load data' });
      }
    },
    []
  );

  const handleLogin = async (event: FormEvent) => {
    event.preventDefault();
    try {
      const result = await api.login(username, password);
      setToken(result.token);
      localStorage.setItem('jobconnect_token', result.token);
      localStorage.setItem('jobconnect_username', result.username);
      setMessage({ type: 'success', text: 'Welcome back!' });
    } catch (error) {
      setMessage({ type: 'error', text: error instanceof Error ? error.message : 'Login failed' });
    }
  };

  const handleLogout = () => {
    setToken(null);
    localStorage.removeItem('jobconnect_token');
    setMessage({ type: 'success', text: 'Logged out' });
  };

  const handleCreateOffer = async (event: FormEvent) => {
    event.preventDefault();
    if (!token || !offerTarget) {
      return;
    }

    setLoading(true);
    try {
      await api.createOffer(token, {
        employeeId: offerTarget.id,
        bikeModel: offerForm.bikeModel,
        durationMonths: offerForm.durationMonths
      });
      setMessage({ type: 'success', text: `Offer created for ${offerTarget.firstName}` });
      setOfferTarget(null);
      setOfferForm({ ...initialOffer });
      await refreshData(token);
    } catch (error) {
      setMessage({ type: 'error', text: error instanceof Error ? error.message : 'Could not create offer' });
    } finally {
      setLoading(false);
    }
  };

  const handleApprove = async (offerId: string | null | undefined) => {
    if (!token || !offerId) {
      setMessage({ type: 'error', text: 'No offer available for approval' });
      return;
    }

    setLoading(true);
    try {
      await api.approveOffer(token, offerId);
      setMessage({ type: 'success', text: 'Lease approved' });
      await refreshData(token);
    } catch (error) {
      setMessage({ type: 'error', text: error instanceof Error ? error.message : 'Could not approve lease' });
    } finally {
      setLoading(false);
    }
  };

  const handleCancel = async (leaseId: string | null | undefined) => {
    if (!token || !leaseId) {
      setMessage({ type: 'error', text: 'No lease selected for cancellation' });
      return;
    }

    setLoading(true);
    try {
      await api.cancelLease(token, leaseId);
      setMessage({ type: 'success', text: 'Lease cancelled' });
      await refreshData(token);
    } catch (error) {
      setMessage({ type: 'error', text: error instanceof Error ? error.message : 'Could not cancel lease' });
    } finally {
      setLoading(false);
    }
  };

  const handleSync = async () => {
    if (!token) {
      return;
    }

    setLoading(true);
    try {
      const response = await api.runSync(token);
      setMessage({ type: 'success', text: `Sync complete (${response.leases} leases)` });
      await refreshData(token);
    } catch (error) {
      setMessage({ type: 'error', text: error instanceof Error ? error.message : 'Sync failed' });
    } finally {
      setLoading(false);
    }
  };

  const leaseLookup = useMemo(() => {
    const map = new Map<number, Lease[]>();
    leases.forEach((lease) => {
      const list = map.get(lease.employeeId) ?? [];
      list.push(lease);
      map.set(lease.employeeId, list);
    });
    return map;
  }, [leases]);

  const renderLogin = () => (
    <div className="card card--medium">
      <h2>JobConnect Login</h2>
      <p className="muted">Use the seeded demo credentials to access the dashboard.</p>
      <form onSubmit={handleLogin} className="form">
        <label>
          Username
          <input value={username} onChange={(event) => setUsername(event.target.value)} />
        </label>
        <label>
          Password
          <input type="password" value={password} onChange={(event) => setPassword(event.target.value)} />
        </label>
        <button type="submit" className="btn btn--primary">Sign in</button>
      </form>
    </div>
  );

  const renderDashboard = () => (
    <div className="layout">
      <header className="layout__header">
        <div>
          <h1>JobConnect Leasing Hub</h1>
          <p className="muted">Manage employee bike leasing offers and JobRad sync</p>
        </div>
        <div className="header__actions">
          <button className="btn" onClick={handleSync} disabled={loading}>Sync now</button>
          <button className="btn btn--ghost" onClick={handleLogout}>Logout</button>
        </div>
      </header>

      {message && (
        <div className={`alert alert--${message.type}`}>
          {message.text}
          <button onClick={() => setMessage(null)} aria-label="Dismiss" className="alert__close">×</button>
        </div>
      )}

      <section className="card">
        <div className="section__header">
          <h2>Employees</h2>
          <span className="muted">{employees.length} records</span>
        </div>
        <div className="table-wrapper">
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th>Department</th>
                <th>Email</th>
                <th>Has Lease</th>
                <th>Lease Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {employees.map((employee) => {
                const employeeLeases = leaseLookup.get(employee.id) ?? [];
                const latestLease = employeeLeases
                  .slice()
                  .sort((a, b) => new Date(b.updatedAt).getTime() - new Date(a.updatedAt).getTime())[0];
                const pendingOffer = employeeLeases.find((lease) => lease.status.toLowerCase() === 'pending');
                const activeLease = employeeLeases.find((lease) => ['approved', 'active'].includes(lease.status.toLowerCase()));

                return (
                  <tr key={employee.id}>
                    <td>
                      <div className="stack">
                        <strong>{employee.firstName} {employee.lastName}</strong>
                        <span className="muted">{employee.externalId}</span>
                      </div>
                    </td>
                    <td>{employee.department}</td>
                    <td>{employee.email}</td>
                    <td>{employee.hasLease ? 'Yes' : 'No'}</td>
                    <td>{latestLease ? `${formatStatus(latestLease.status)}${latestLease.leaseId ? ` (${latestLease.leaseId})` : ''}` : '—'}</td>
                    <td>
                      <div className="actions">
                        <button className="btn btn--small" onClick={() => setOfferTarget(employee)} disabled={loading}>
                          Create offer
                        </button>
                        <button
                          className="btn btn--small"
                          onClick={() => handleApprove(pendingOffer?.offerId)}
                          disabled={loading || !pendingOffer}
                        >
                          Approve
                        </button>
                        <button
                          className="btn btn--small btn--danger"
                          onClick={() => handleCancel(activeLease?.leaseId)}
                          disabled={loading || !activeLease?.leaseId}
                        >
                          Cancel
                        </button>
                      </div>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </section>

      <section className="card">
        <div className="section__header">
          <h2>Leases</h2>
          <span className="muted">{leases.length} tracked</span>
        </div>
        <div className="table-wrapper">
          <table>
            <thead>
              <tr>
                <th>Lease ID</th>
                <th>Employee</th>
                <th>Status</th>
                <th>Monthly Rate (€)</th>
                <th>Offer ID</th>
                <th>Updated</th>
              </tr>
            </thead>
            <tbody>
              {leases.map((lease) => {
                const employee = employees.find((item) => item.id === lease.employeeId);
                return (
                  <tr key={lease.id}>
                    <td>{lease.leaseId ?? '—'}</td>
                    <td>{employee ? `${employee.firstName} ${employee.lastName}` : lease.employeeId}</td>
                    <td>{formatStatus(lease.status)}</td>
                    <td>{lease.monthlyRate.toFixed(2)}</td>
                    <td>{lease.offerId ?? '—'}</td>
                    <td>{new Date(lease.updatedAt).toLocaleString()}</td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );

  return (
    <div className="page">
      {initializing ? <div className="spinner">Loading data…</div> : token ? renderDashboard() : renderLogin()}

      {offerTarget && (
        <div className="modal__backdrop" role="dialog" aria-modal="true">
          <div className="modal">
            <header className="modal__header">
              <h3>Create offer for {offerTarget.firstName} {offerTarget.lastName}</h3>
              <button className="btn btn--ghost" onClick={() => setOfferTarget(null)}>×</button>
            </header>
            <form className="form" onSubmit={handleCreateOffer}>
              <label>
                Bike model
                <input
                  value={offerForm.bikeModel}
                  onChange={(event) => setOfferForm((current) => ({ ...current, bikeModel: event.target.value }))}
                  required
                />
              </label>
              <label>
                Duration (months)
                <input
                  type="number"
                  min={6}
                  max={48}
                  value={offerForm.durationMonths}
                  onChange={(event) => setOfferForm((current) => ({ ...current, durationMonths: Number(event.target.value) }))}
                  required
                />
              </label>
              <div className="modal__actions">
                <button type="button" className="btn" onClick={() => setOfferTarget(null)}>Cancel</button>
                <button type="submit" className="btn btn--primary" disabled={loading}>Create offer</button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};

export default App;
