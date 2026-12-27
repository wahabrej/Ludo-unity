from __future__ import annotations

import random
from dataclasses import dataclass, field
from typing import Dict, List, Optional

MAIN_PATH_LENGTH = 52
HOME_COLUMN_CELLS = 5
FINISHED_PROGRESS = MAIN_PATH_LENGTH + HOME_COLUMN_CELLS - 1  # 56

SAFE_CELLS = frozenset({0, 8, 13, 21, 26, 34, 39, 47})

COLORS: List[str] = ["red", "green", "yellow", "blue"]

PLAYER_START_CELL: Dict[str, int] = {
    "red": 0,
    "green": 13,
    "yellow": 26,
    "blue": 39,
}

TOKENS_PER_PLAYER = 4
RECONNECT_WINDOW_SECONDS = 30

POINTS_WIN = 3
POINTS_DRAW = 1
TOURNAMENT_WIN_BONUS = 10


class TokenState:
    BASE = "base"
    ON_PATH = "on_path"
    HOME_COLUMN = "home_column"
    FINISHED = "finished"


@dataclass
class Token:
    token_id: int
    player_id: str
    color: str
    progress: Optional[int] = None  # None = base, 0-51 path, 52-55 home column, 56 = finished

    @property
    def state(self) -> str:
        if self.progress is None:
            return TokenState.BASE
        if self.progress >= FINISHED_PROGRESS:
            return TokenState.FINISHED
        if self.progress >= MAIN_PATH_LENGTH:
            return TokenState.HOME_COLUMN
        return TokenState.ON_PATH

    @property
    def path_position(self) -> Optional[int]:
        if self.state != TokenState.ON_PATH:
            return None
        start = PLAYER_START_CELL[self.color]
        return (start + self.progress) % MAIN_PATH_LENGTH

    @property
    def home_step(self) -> Optional[int]:
        if self.state != TokenState.HOME_COLUMN:
            return None
        return self.progress - MAIN_PATH_LENGTH

    def to_dict(self) -> dict:
        return {
            "token_id": self.token_id,
            "player_id": self.player_id,
            "color": self.color,
            "state": self.state,
            "path_position": self.path_position,
            "home_step": self.home_step,
            "progress": self.progress,
        }


@dataclass
class Player:
    user_id: str
    username: str
    color: str
    tokens: List[Token] = field(default_factory=list)

    def add_token(self, token_id: int) -> None:
        self.tokens.append(Token(token_id, self.user_id, self.color))

    def to_dict(self) -> dict:
        return {
            "user_id": self.user_id,
            "username": self.username,
            "color": self.color,
            "tokens": [t.to_dict() for t in self.tokens],
        }

    def all_finished(self) -> bool:
        return all(t.state == TokenState.FINISHED for t in self.tokens)


class Game:
    """Server-authoritative Ludo match state and rules."""

    def __init__(
        self,
        match_id: str,
        user_ids: List[str],
        usernames: Optional[Dict[str, str]] = None,
        user_colors: Optional[Dict[str, str]] = None,
    ):
        self.match_id = match_id
        usernames = usernames or {}
        user_colors = user_colors or {}
        self.colors = [user_colors.get(uid, COLORS[i % len(COLORS)]) for i, uid in enumerate(user_ids)]
        self.turn_order: List[str] = list(user_ids)
        self.current_turn_index = 0
        self.die_value: Optional[int] = None
        self.consecutive_sixes = 0
        self.status = "waiting"  # waiting, playing, game_over
        self.winner_order: List[str] = []
        self.players: Dict[str, Player] = {}

        for i, user_id in enumerate(user_ids):
            color = self.colors[i]
            user_colors[user_id] = color
            player = Player(user_id, usernames.get(user_id, user_id), color)
            for tid in range(TOKENS_PER_PLAYER):
                player.add_token(tid)
            self.players[user_id] = player

    def start(self) -> None:
        self.status = "playing"

    @property
    def current_turn_player(self) -> Optional[str]:
        if not self.turn_order:
            return None
        return self.turn_order[self.current_turn_index % len(self.turn_order)]

    def next_turn(self) -> None:
        self.current_turn_index = (self.current_turn_index + 1) % len(self.turn_order)
        self.die_value = None
        self.consecutive_sixes = 0

    def add_player(self, user_id: str, username: str, color: Optional[str] = None) -> bool:
        if user_id in self.players:
            return False
        if len(self.players) >= len(COLORS):
            return False
        used = {p.color for p in self.players.values()}
        if color is None or color in used:
            for c in COLORS:
                if c not in used:
                    color = c
                    break
            if color is None:
                return False
        self.colors.append(color)
        self.turn_order.append(user_id)
        player = Player(user_id, username, color)
        for tid in range(TOKENS_PER_PLAYER):
            player.add_token(tid)
        self.players[user_id] = player
        return True

    def _all_tokens(self) -> List[Token]:
        out: List[Token] = []
        for p in self.players.values():
            out.extend(p.tokens)
        return out

    def valid_moves(self, user_id: str) -> List[dict]:
        """Return valid {token_id, new_progress} moves for the current die value."""
        if self.die_value is None:
            return []
        d = self.die_value
        moves: List[dict] = []
        player = self.players.get(user_id)
        if not player:
            return []
        for t in player.tokens:
            if t.state == TokenState.BASE:
                if d == 6:
                    moves.append({"token_id": t.token_id, "new_progress": 0})
            elif t.state == TokenState.ON_PATH:
                new_progress = t.progress + d
                # From the main path you may only stay on path or enter home
                # column at exactly progress 52. Cannot jump into mid home column.
                if new_progress <= MAIN_PATH_LENGTH:  # 0..51 path, or 52 = enter home
                    moves.append({"token_id": t.token_id, "new_progress": new_progress})
            elif t.state == TokenState.HOME_COLUMN:
                new_progress = t.progress + d
                if new_progress <= FINISHED_PROGRESS:
                    moves.append({"token_id": t.token_id, "new_progress": new_progress})
            # FINISHED tokens cannot move
        return moves

    def roll_dice(self, user_id: str) -> dict:
        if self.status != "playing":
            return {"ok": False, "error": "game not started"}
        if self.current_turn_player != user_id:
            return {"ok": False, "error": "not your turn"}
        if self.die_value is not None:
            return {"ok": False, "error": "dice already rolled; move a token first"}

        value = random.randint(1, 6)
        self.die_value = value

        if value == 6:
            self.consecutive_sixes += 1
            if self.consecutive_sixes >= 3:
                self.consecutive_sixes = 0
                self.next_turn()
                return {
                    "ok": True,
                    "value": value,
                    "extra_turn": False,
                    "turn_passed": True,
                    "three_sixes": True,
                }
        else:
            self.consecutive_sixes = 0

        moves = self.valid_moves(user_id)
        if not moves:
            self.next_turn()
            return {
                "ok": True,
                "value": value,
                "extra_turn": False,
                "turn_passed": True,
                "no_moves": True,
            }

        extra_turn = value == 6 and self.consecutive_sixes < 3
        return {
            "ok": True,
            "value": value,
            "extra_turn": extra_turn,
            "turn_passed": False,
            "valid_moves": moves,
        }

    def _capture_opponents(self, user_id: str, path_position: int) -> List[dict]:
        captured: List[dict] = []
        for other in self._all_tokens():
            if other.player_id == user_id:
                continue
            if (
                other.state == TokenState.ON_PATH
                and other.path_position == path_position
                and path_position not in SAFE_CELLS
            ):
                other.progress = None  # send back to base
                captured.append(
                    {
                        "token_id": other.token_id,
                        "player_id": other.player_id,
                        "color": other.color,
                        "path_position": path_position,
                    }
                )
        return captured

    def move_token(self, user_id: str, token_id: int) -> dict:
        if self.status != "playing":
            return {"ok": False, "error": "game not started"}
        if self.current_turn_player != user_id:
            return {"ok": False, "error": "not your turn"}
        if self.die_value is None:
            return {"ok": False, "error": "roll the dice first"}

        player = self.players.get(user_id)
        if not player:
            return {"ok": False, "error": "player not found"}

        token = next((t for t in player.tokens if t.token_id == token_id), None)
        if token is None:
            return {"ok": False, "error": "token not found"}

        d = self.die_value

        if token.state == TokenState.BASE:
            if d != 6:
                return {"ok": False, "error": "need a 6 to leave base"}
            new_progress = 0
        elif token.state == TokenState.ON_PATH:
            new_progress = token.progress + d
            if new_progress > MAIN_PATH_LENGTH:  # cannot jump into mid home column
                return {"ok": False, "error": "invalid move from path"}
        elif token.state == TokenState.HOME_COLUMN:
            new_progress = token.progress + d
            if new_progress > FINISHED_PROGRESS:
                return {"ok": False, "error": "move overshoots finish"}
        else:
            return {"ok": False, "error": "token already finished"}

        token.progress = new_progress
        captured: List[dict] = []

        # Capture only on main-path non-safe cells.
        if token.state == TokenState.ON_PATH:
            pos = token.path_position
            if pos is not None and pos not in SAFE_CELLS:
                captured = self._capture_opponents(user_id, pos)

        game_over = False
        winner: Optional[str] = None
        if player.all_finished():
            self.status = "game_over"
            game_over = True
            winner = user_id
            if user_id not in self.winner_order:
                self.winner_order.append(user_id)

        # Turn resolution
        if game_over:
            self.next_turn()
            return {
                "ok": True,
                "captured": captured,
                "game_over": True,
                "winner": winner,
                "extra_turn": False,
            }

        if d == 6 and self.consecutive_sixes < 3:
            # Extra turn: same player rolls again; die reset.
            self.die_value = None
            return {
                "ok": True,
                "captured": captured,
                "game_over": False,
                "winner": None,
                "extra_turn": True,
            }

        self.next_turn()
        return {
            "ok": True,
            "captured": captured,
            "game_over": False,
            "winner": None,
            "extra_turn": False,
        }

    def to_dict(self) -> dict:
        return {
            "match_id": self.match_id,
            "status": self.status,
            "colors": self.colors,
            "turn_order": self.turn_order,
            "current_turn_index": self.current_turn_index,
            "current_turn": self.current_turn_player,
            "die_value": self.die_value,
            "consecutive_sixes": self.consecutive_sixes,
            "winner_order": self.winner_order,
            "players": [p.to_dict() for p in self.players.values()],
        }

    def snapshot(self) -> dict:
        return self.to_dict()

    @classmethod
    def restore(cls, data: dict) -> "Game":
        game = cls.__new__(cls)
        game.match_id = data["match_id"]
        game.colors = data.get("colors", COLORS[: len(data["turn_order"])])
        game.turn_order = data.get("turn_order", [])
        game.current_turn_index = data.get("current_turn_index", 0)
        game.die_value = data.get("die_value")
        game.consecutive_sixes = data.get("consecutive_sixes", 0)
        game.status = data.get("status", "playing")
        game.winner_order = data.get("winner_order", [])
        game.players = {}
        for pd in data.get("players", []):
            player = Player(pd["user_id"], pd.get("username", pd["user_id"]), pd.get("color", "red"))
            for td in pd.get("tokens", []):
                t = Token(
                    token_id=td["token_id"],
                    player_id=td["player_id"],
                    color=td.get("color", "red"),
                    progress=td.get("progress"),
                )
                player.tokens.append(t)
            game.players[player.user_id] = player
        return game
