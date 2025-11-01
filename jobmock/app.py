from __future__ import annotations

import itertools
import os
from datetime import datetime
from typing import Dict, List

from fastapi import Depends, FastAPI, Header, HTTPException, status
from pydantic import BaseModel, Field

app = FastAPI(title="JobMock API", version="1.0.0")

API_KEY = os.getenv("JOBMOCK_API_KEY", "mock_key_123")
DEFAULT_MONTHLY_RATE = 89.99

_offer_sequence = itertools.count(1001)
_lease_sequence = itertools.count(1001)
_offers: Dict[str, Offer] = {}
_leases: Dict[str, Lease] = {}


class OfferRequest(BaseModel):
    employeeId: int = Field(..., gt=0)
    bikeModel: str
    durationMonths: int = Field(..., ge=6, le=48)


class OfferResponse(BaseModel):
    offerId: str
    employeeId: int
    monthlyRate: float
    status: str


class ApproveRequest(BaseModel):
    offerId: str


class CancelRequest(BaseModel):
    status: str


class LeaseResponse(BaseModel):
    leaseId: str
    employeeId: int
    offerId: str | None = None
    status: str
    monthlyRate: float


class Offer(BaseModel):
    offerId: str
    employeeId: int
    bikeModel: str
    durationMonths: int
    monthlyRate: float
    status: str
    createdAt: datetime


class Lease(BaseModel):
    leaseId: str
    employeeId: int
    offerId: str
    status: str
    monthlyRate: float
    createdAt: datetime
    updatedAt: datetime


def verify_api_key(x_api_key: str = Header(...)) -> None:
    if x_api_key != API_KEY:
        raise HTTPException(status_code=status.HTTP_401_UNAUTHORIZED, detail="Invalid API key")


def _next_offer_id() -> str:
    return f"O{next(_offer_sequence)}"


def _next_lease_id() -> str:
    return f"L{next(_lease_sequence)}"


@app.get("/healthz")
def health() -> dict[str, str]:
    return {"status": "ok"}


@app.post("/api/v1/offers", response_model=OfferResponse, dependencies=[Depends(verify_api_key)])
def create_offer(request: OfferRequest) -> OfferResponse:
    offer_id = _next_offer_id()
    monthly_rate = round(DEFAULT_MONTHLY_RATE + (request.durationMonths - 12) * 0.75, 2)
    offer = Offer(
        offerId=offer_id,
        employeeId=request.employeeId,
        bikeModel=request.bikeModel,
        durationMonths=request.durationMonths,
        monthlyRate=monthly_rate,
        status="pending",
        createdAt=datetime.utcnow(),
    )
    _offers[offer_id] = offer
    return OfferResponse(
        offerId=offer.offerId,
        employeeId=offer.employeeId,
        monthlyRate=offer.monthlyRate,
        status=offer.status,
    )


@app.post("/api/v1/leases", response_model=LeaseResponse, dependencies=[Depends(verify_api_key)])
def approve_offer(request: ApproveRequest) -> LeaseResponse:
    offer = _offers.get(request.offerId)
    if not offer:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Offer not found")

    existing = next((lease for lease in _leases.values() if lease.offerId == request.offerId), None)
    if existing:
        existing.status = "approved"
        existing.updatedAt = datetime.utcnow()
        offer.status = "approved"
        return LeaseResponse(**existing.dict())

    lease_id = _next_lease_id()
    lease = Lease(
        leaseId=lease_id,
        employeeId=offer.employeeId,
        offerId=offer.offerId,
        status="approved",
        monthlyRate=offer.monthlyRate,
        createdAt=datetime.utcnow(),
        updatedAt=datetime.utcnow(),
    )
    _leases[lease_id] = lease
    offer.status = "approved"
    return LeaseResponse(**lease.dict())


@app.put("/api/v1/leases/{lease_id}", response_model=LeaseResponse, dependencies=[Depends(verify_api_key)])
def update_lease(lease_id: str, payload: CancelRequest) -> LeaseResponse:
    lease = _leases.get(lease_id)
    if not lease:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Lease not found")

    if payload.status not in {"approved", "cancelled"}:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail="Invalid status")

    lease.status = payload.status
    lease.updatedAt = datetime.utcnow()

    offer = _offers.get(lease.offerId)
    if offer:
        offer.status = payload.status

    return LeaseResponse(**lease.dict())


@app.get("/api/v1/leases", response_model=List[LeaseResponse])
def list_leases() -> List[LeaseResponse]:
    return [LeaseResponse(**lease.dict()) for lease in _leases.values()]


def seed_data() -> None:
    offer_id = "O500"
    lease_id = "L500"
    offer = Offer(
        offerId=offer_id,
        employeeId=1,
        bikeModel="Cube Kathmandu Hybrid",
        durationMonths=36,
        monthlyRate=DEFAULT_MONTHLY_RATE,
        status="active",
        createdAt=datetime.utcnow(),
    )
    lease = Lease(
        leaseId=lease_id,
        employeeId=1,
        offerId=offer_id,
        status="active",
        monthlyRate=DEFAULT_MONTHLY_RATE,
        createdAt=datetime.utcnow(),
        updatedAt=datetime.utcnow(),
    )
    _offers[offer_id] = offer
    _leases[lease_id] = lease


seed_data()
