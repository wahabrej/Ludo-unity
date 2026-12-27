from __future__ import annotations

import json
from typing import Optional

from fastapi import FastAPI, WebSocket, WebSocketDisconnect, Query
from fastapi.middleware.cors import CORSMiddleware

from app.config import settings
from app.database import init_db
from app.services.room_manager import RoomManager
from app.services.game_engine import Game

app = FastAPI(title="Ludo Tournament Backend", version="0.1.0")

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

room_manager = RoomManager()


@app.on_event("startup")
async def on_startup() -> None:
    await init_db()


@app.get("/health")
async def health() -> dict:
    return {"status": "ok"}


@app.websocket("/ws/match/{match_id}")
async def ws_match(
    websocket: WebSocket,
    match_id: str,
    token: Optional[str] = Query(default=None),
    username: Optional[str] = Query(default=None),
) -> None:
    # --- Authentication (P0: guest allowed; JWT enforced from P1) ---
    display_name = username or "Guest"
    user_id = display_name
    if token:
        try:
            from jose import jwt, JWTError

            payload = jwt.decode(
                token, settings.JWT_SECRET, algorithms=[settings.JWT_ALGORITHM]
            )
            user_id = payload.get("sub", user_id)
            display_name = payload.get("username", display_name)
        except JWTError:
            await websocket.close(code=4001)
            return

    await room_manager.connect(match_id, user_id, display_name, websocket)

    try:
        while True:
            text = await websocket.receive_text()
            try:
                msg = json.loads(text)
            except json.JSONDecodeError:
                await websocket.send_text(
                    json.dumps({"event_type": "ERROR", "error": "invalid JSON"})
                )
                continue

            action_type = msg.get("action_type")
            payload = msg.get("payload", {}) or {}

            room = room_manager.get_room(match_id)
            if room is None or room.game is None:
                await websocket.send_text(
                    json.dumps(
                        {
                            "event_type": "ERROR",
                            "error": "match not initialized",
                        }
                    )
                )
                continue

            game: Game = room.game  # type: ignore[name-defined]
            result: dict = {"ok": False, "error": "unknown action"}

            if action_type == "JOIN_ROOM":
                result = {"ok": True}
            elif action_type == "ROLL_DICE":
                result = game.roll_dice(user_id)
            elif action_type == "MOVE_TOKEN":
                result = game.move_token(user_id, payload.get("token_id"))
            else:
                await websocket.send_text(
                    json.dumps({"event_type": "ERROR", "error": "unknown action"})
                )
                continue

            # Broadcast the authoritative state to every client in the room.
            await room.broadcast(
                {
                    "event_type": "STATE_UPDATE",
                    "action": action_type,
                    "result": result,
                    "game_state": game.snapshot(),
                },
            )

    except WebSocketDisconnect:
        await room_manager.disconnect(match_id, user_id)
