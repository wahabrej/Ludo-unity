import uuid
from datetime import datetime
from sqlalchemy import String, Column, DateTime, Integer
from app.models.base import Base, GUID


class Match(Base):
    __tablename__ = "matches"

    id = Column(GUID, primary_key=True, default=uuid.uuid4)
    tournament_id = Column(GUID, nullable=True, index=True)
    status = Column(String(32), default="waiting")  # waiting, ongoing, completed, abandoned
    winner_id = Column(GUID, nullable=True, index=True)
    created_at = Column(DateTime, default=datetime.utcnow)
    completed_at = Column(DateTime, nullable=True)

    def to_dict(self):
        return {
            "id": str(self.id),
            "tournament_id": str(self.tournament_id) if self.tournament_id else None,
            "status": self.status,
            "winner_id": str(self.winner_id) if self.winner_id else None,
            "created_at": self.created_at.isoformat() if self.created_at else None,
            "completed_at": self.completed_at.isoformat() if self.completed_at else None,
        }


class MatchPlayer(Base):
    __tablename__ = "match_players"

    id = Column(GUID, primary_key=True, default=uuid.uuid4)
    match_id = Column(GUID, nullable=False, index=True)
    user_id = Column(GUID, nullable=False, index=True)
    color = Column(String(16), nullable=False)
    rank = Column(Integer, nullable=True)
    joined_at = Column(DateTime, default=datetime.utcnow)
