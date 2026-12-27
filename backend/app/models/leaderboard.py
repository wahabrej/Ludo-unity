import uuid
from datetime import datetime
from sqlalchemy import Column, DateTime, Integer
from app.models.base import Base, GUID


class Leaderboard(Base):
    __tablename__ = "leaderboard"

    user_id = Column(GUID, primary_key=True, index=True)
    total_points = Column(Integer, default=0)
    wins = Column(Integer, default=0)
    draws = Column(Integer, default=0)
    losses = Column(Integer, default=0)
    matches_played = Column(Integer, default=0)
    updated_at = Column(DateTime, default=datetime.utcnow)

    def to_dict(self):
        return {
            "user_id": str(self.user_id),
            "total_points": self.total_points,
            "wins": self.wins,
            "draws": self.draws,
            "losses": self.losses,
            "matches_played": self.matches_played,
            "updated_at": self.updated_at.isoformat() if self.updated_at else None,
        }
