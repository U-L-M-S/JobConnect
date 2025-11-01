#!/usr/bin/env bash
set -euo pipefail

API_URL=${API_URL:-http://api:8081}
FRONTEND_URL=${FRONTEND_URL:-http://frontend:8080}
JOBMOCK_URL=${JOBMOCK_URL:-http://jobmock:8082}
MAX_RETRIES=${MAX_RETRIES:-60}
SLEEP_SECONDS=${SLEEP_SECONDS:-5}

function wait_for() {
  local name=$1
  local url=$2
  echo "Waiting for ${name} at ${url}"
  local attempt=0
  until curl -sSf "${url}" >/dev/null 2>&1; do
    attempt=$((attempt + 1))
    if [ "${attempt}" -ge "${MAX_RETRIES}" ]; then
      echo "${name} did not become ready" >&2
      exit 1
    fi
    sleep "${SLEEP_SECONDS}"
  done
  echo "${name} is healthy"
}

wait_for "API" "${API_URL}/healthz"
wait_for "JobMock" "${JOBMOCK_URL}/healthz"
wait_for "Frontend" "${FRONTEND_URL}"

echo "Logging in as demo user"
LOGIN_RESPONSE=$(curl -sS -X POST "${API_URL}/api/auth/login"   -H 'Content-Type: application/json'   -d '{"username":"demo","password":"demo123!"}')
TOKEN=$(echo "${LOGIN_RESPONSE}" | jq -r '.token')
if [ -z "${TOKEN}" ] || [ "${TOKEN}" = "null" ]; then
  echo "Failed to authenticate" >&2
  echo "Response: ${LOGIN_RESPONSE}" >&2
  exit 1
fi

EMPLOYEES=$(curl -sS "${API_URL}/api/employees" -H "Authorization: Bearer ${TOKEN}")
COUNT=$(echo "${EMPLOYEES}" | jq 'length')
if [ "${COUNT}" -lt 3 ]; then
  echo "Expected at least 3 employees but found ${COUNT}" >&2
  exit 1
fi

echo "Found ${COUNT} employees"
TARGET_EMPLOYEE=$(echo "${EMPLOYEES}" | jq 'map(select(.externalId == "E101"))[0].id')
if [ "${TARGET_EMPLOYEE}" = "null" ]; then
  echo "Could not locate employee E101" >&2
  exit 1
fi

CREATE_PAYLOAD=$(jq -n --argjson id "${TARGET_EMPLOYEE}" '{employeeId: $id, bikeModel: "Canyon Commuter", durationMonths: 24}')
OFFER_RESPONSE=$(curl -sS -X POST "${API_URL}/api/leases/offers"   -H "Authorization: Bearer ${TOKEN}"   -H 'Content-Type: application/json'   -d "${CREATE_PAYLOAD}")
OFFER_ID=$(echo "${OFFER_RESPONSE}" | jq -r '.offerId')
if [ -z "${OFFER_ID}" ] || [ "${OFFER_ID}" = "null" ]; then
  echo "Offer creation failed: ${OFFER_RESPONSE}" >&2
  exit 1
fi

echo "Created offer ${OFFER_ID}"

APPROVE_PAYLOAD=$(jq -n --arg offerId "${OFFER_ID}" '{offerId: $offerId}')
APPROVE_RESPONSE=$(curl -sS -X POST "${API_URL}/api/leases/approve"   -H "Authorization: Bearer ${TOKEN}"   -H 'Content-Type: application/json'   -d "${APPROVE_PAYLOAD}")
LEASE_ID=$(echo "${APPROVE_RESPONSE}" | jq -r '.leaseId')
STATUS=$(echo "${APPROVE_RESPONSE}" | jq -r '.status')
if [ -z "${LEASE_ID}" ] || [ "${LEASE_ID}" = "null" ]; then
  echo "Lease approval failed: ${APPROVE_RESPONSE}" >&2
  exit 1
fi

echo "Lease ${LEASE_ID} is ${STATUS}"

LEASES=$(curl -sS "${API_URL}/api/leases" -H "Authorization: Bearer ${TOKEN}")
MATCH=$(echo "${LEASES}" | jq --arg leaseId "${LEASE_ID}" 'map(select(.leaseId == $leaseId)) | length')
if [ "${MATCH}" -eq 0 ]; then
  echo "Approved lease not returned in leases endpoint" >&2
  exit 1
fi

echo "SMOKE TEST PASSED"
