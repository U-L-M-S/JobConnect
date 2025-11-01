CREATE TABLE IF NOT EXISTS users (
    id SERIAL PRIMARY KEY,
    username TEXT NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,
    password_salt TEXT NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS employees (
    id SERIAL PRIMARY KEY,
    external_id TEXT NOT NULL UNIQUE,
    first_name TEXT NOT NULL,
    last_name TEXT NOT NULL,
    department TEXT NOT NULL,
    email TEXT NOT NULL,
    has_lease BOOLEAN NOT NULL DEFAULT FALSE,
    jobrad_employee_id TEXT
);

CREATE TABLE IF NOT EXISTS leases (
    id SERIAL PRIMARY KEY,
    employee_id INTEGER NOT NULL REFERENCES employees(id),
    offer_id TEXT,
    lease_id TEXT,
    status TEXT NOT NULL,
    monthly_rate NUMERIC(10,2) NOT NULL DEFAULT 0,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS event_log (
    id SERIAL PRIMARY KEY,
    source TEXT NOT NULL,
    event_type TEXT NOT NULL,
    payload_json JSONB NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

INSERT INTO users (username, password_hash, password_salt)
VALUES ('demo', 'seeded-hash', 'seeded-salt')
ON CONFLICT (username) DO NOTHING;

INSERT INTO employees (external_id, first_name, last_name, department, email, has_lease, jobrad_employee_id)
VALUES
    ('E100', 'Maria', 'Klein', 'Marketing', 'maria.klein@example.com', TRUE, 'JR-100'),
    ('E101', 'Jonas', 'Weber', 'IT', 'jonas.weber@example.com', FALSE, NULL),
    ('E102', 'Lara', 'Schmidt', 'HR', 'lara.schmidt@example.com', FALSE, NULL)
ON CONFLICT (external_id) DO NOTHING;

INSERT INTO leases (employee_id, offer_id, lease_id, status, monthly_rate)
SELECT id, 'O500', 'L500', 'Active', 89.99
FROM employees
WHERE external_id = 'E100'
ON CONFLICT DO NOTHING;
