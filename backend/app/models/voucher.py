import uuid
from datetime import datetime
from sqlalchemy import String, Column, DateTime
from app.models.base import Base, GUID


class Voucher(Base):
    __tablename__ = "vouchers"

    id = Column(GUID, primary_key=True, default=uuid.uuid4)
    code = Column(String(64), unique=True, index=True, nullable=False)
    description = Column(String(256), nullable=True)
    created_by = Column(GUID, nullable=True)
    created_at = Column(DateTime, default=datetime.utcnow)
    expires_at = Column(DateTime, nullable=True)

    def to_dict(self):
        return {
            "id": str(self.id),
            "code": self.code,
            "description": self.description,
            "created_by": str(self.created_by) if self.created_by else None,
            "created_at": self.created_at.isoformat() if self.created_at else None,
            "expires_at": self.expires_at.isoformat() if self.expires_at else None,
        }


class UserVoucher(Base):
    __tablename__ = "user_vouchers"

    id = Column(GUID, primary_key=True, default=uuid.uuid4)
    voucher_id = Column(GUID, nullable=False, index=True)
    user_id = Column(GUID, nullable=False, index=True)
    redeemed_at = Column(DateTime, default=datetime.utcnow)
