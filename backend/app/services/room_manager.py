from __future__ import annotations

import asyncio
import json
import time
from typing import Dict, Optional

from fastapi import WebSocket

from app.services.game_engine import Game, COLORS, TOKENS_PER_PLAYER

RECONNECT_WINDOW_SECONDS = 30


class PlayerSession:
    def __init__(self, user_id: str, username: str, websocket: WebSocket, color: str):
        self.user_id = user_id
        self.username = username
        self.websocket = websocket
        self.color = color
        self.connected = True
        self.disconnected_at: Optional[float] = None


class Room:
    def __init__(self, match_id: str):
        self.match_id = match_id
        self.game: Optional[Game] = None
        self.sessions: Dict[str, PlayerSession] = {}
        self.user_colors: Dict[str, str] = {}
        self.lock = asyncio.Lock()
        self.reconnect_task: Optional[asyncio.Task] = None

    def _free_color(self) -> Optional[str]:
        used = set(self.user_colors.values())
        for c in COLORS:
            if c not in used:
                return c
        return None

    def start_game(self, user_ids: list[str], usernames: Dict[str, str]) -> None:
        colors = [COLORS[i % len(COLORS)] for i in range(len(user_ids))]
        self.user_colors = {uid: colors[i] for i, uid in enumerate(user_ids)}
        self.game = Game(self.match_id, user_ids, usernames, self.user_colors)
        self.game.start()

    def add_session(self, user_id: str, username: str, websocket: WebSocket) -> None:
        color = self.user_colors.get(user_id)
        if color is None:
            color = self._free_color() or "red"
            self.user_colors[user_id] = color

        sess = PlayerSession(user_id, username, websocket, color)
        sess.connected = True
        sess.disconnected_at = None
        self.sessions[user_id] = sess

        if self.game is not None and user_id not in self.game.players:
            self.game.add_player(user_id, username, color)

        if self.reconnect_task and not self.reconnect_task.done():
            self.reconnect_task.cancel()
            self.reconnect_task = None

    def remove_session(self, user_id: str) -> None:
        sess = self.sessions.get(user_id)
        if sess:
            sess.connected = False
            sess.disconnected_at = time.time()

    def get_session(self, user_id: str) -> Optional[PlayerSession]:
        return self.sessions.get(user_id)

    def is_connected(self, user_id: str) -> bool:
        sess = self.sessions.get(user_id)
        return bool(sess and sess.connected)

    def should_auto_ai(self, user_id: str) -> bool:
        sess = self.sessions.get(user_id)
        if not sess or sess.connected:
            return False
        if sess.disconnected_at is None:
            return False
        return (time.time() - sess.disconnected_at) > RECONNECT_WINDOW_SECONDS

    async def _safe_send(self, sess: PlayerSession, data: str) -> bool:
        try:
            await sess.websocket.send_text(data)
            return True
        except Exception:
            sess.connected = False
            return False

    async def broadcast(self, message: dict, exclude: Optional[str] = None) -> None:
        data = json.dumps(message)
        for uid, sess in list(self.sessions.items()):
            if exclude and uid == exclude:
                continue
            await self._safe_send(sess, data)

    async def send_to(self, user_id: str, message: dict) -> None:
        sess = self.sessions.get(user_id)
        if sess:
            await self._safe_send(sess, json.dumps(message))

    def snapshot(self) -> dict:
        return {
            "match_id": self.match_id,
            "game_state": self.game.snapshot() if self.game else None,
            "connected_players": [uid for uid, s in self.sessions.items() if s.connected],
            "user_colors": self.user_colors,
        }


class RoomManager:
    def __init__(self):
        self.rooms: Dict[str, Room] = {}

    def get_or_create_room(self, match_id: str) -> Room:
        if match_id not in self.rooms:
            self.rooms[match_id] = Room(match_id)
        return self.rooms[match_id]

    def get_room(self, match_id: str) -> Optional[Room]:
        return self.rooms.get(match_id)

    async def connect(
        self,
        match_id: str,
        user_id: str,
        username: str,
        websocket: WebSocket,
        start_if_empty: bool = True,
    ) -> Room:
        await websocket.accept()
        room = self.get_or_create_room(match_id)
        async with room.lock:
            room.add_session(user_id, username, websocket)
            if room.game is None and start_if_empty:
                room.start_game([user_id], {user_id: username})
            elif room.game is not None and user_id not in room.game.players:
                room.game.add_player(user_id, username, room.user_colors.get(user_id))
        await room.broadcast(
            {
                "event_type": "STATE_UPDATE",
                "game_state": room.game.snapshot() if room.game else None,
            }
        )
        return room

    async def disconnect(self, match_id: str, user_id: str) -> None:
        room = self.get_room(match_id)
        if not room:
            return
        async with room.lock:
            room.remove_session(user_id)
            room.reconnect_task = asyncio.create_task(self._reconnect_window(room, user_id))

    async def _reconnect_window(self, room: Room, user_id: str) -> None:
        try:
            await asyncio.sleep(RECONNECT_WINDOW_SECONDS)
        except asyncio.CancelledError:
            return
        async with room.lock:
            sess = room.sessions.get(user_id)
            if sess and not sess.connected:
                # P4: AI takeover would be triggered here. For P0 the seat stays
                # marked disconnected and the player can still reconnect within
                # the window handled at connect time.
                pass

    async def broadcast(self, match_id: str, message: dict, exclude: Optional[str] = None) -> None:
        room = self.get_room(match_id)
        if room:
            await room.broadcast(message, exclude=exclude)

    async def send_to(self, match_id: str, user_id: str, message: dict) -> None:
        room = self.get_room(match_id)
        if room:
            await room.send_to(user_id, message)
