import uuid
from datetime import datetime
from sqlalchemy import String, Column, DateTime, Integer
from app.models.base import Base, GUID


class Tournament(Base):
    __tablename__ = "tournaments"

    id = Column(GUID, primary_key=True, default=uuid.uuid4)
    name = Column(String(128), nullable=False)
    description = Column(String(512), nullable=True)
    status = Column(String(32), default="registration")  # registration, ongoing, completed, cancelled
    max_players = Column(Integer, default=4)
    created_by = Column(GUID, nullable=True)
    created_at = Column(DateTime, default=datetime.utcnow)
    started_at = Column(DateTime, nullable=True)
    ended_at = Column(DateTime, nullable=True)

    def to_dict(self):
        return {
            "id": str(self.id),
            "name": self.name,
            "description": self.description,
            "status": self.status,
            "max_players": self.max_players,
            "created_by": str(self.created_by) if self.created_by else None,
            "created_at": self.created_at.isoformat() if self.created_at else None,
            "started_at": self.started_at.isoformat() if self.started_at else None,
            "ended_at": self.ended_at.isoformat() if self.ended_at else None,
        }


class TournamentParticipant(Base):
    __tablename__ = "tournament_participants"

    id = Column(GUID, primary_key=True, default=uuid.uuid4)
    tournament_id = Column(GUID, nullable=False, index=True)
    user_id = Column(GUID, nullable=False, index=True)
    joined_at = Column(DateTime, default=datetime.utcnow)
