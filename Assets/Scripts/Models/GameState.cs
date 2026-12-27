using System;
using System.Collections.Generic;

namespace LudoTournament.Models
{
    [Serializable]
    public class TokenDto
    {
        public int token_id;
        public string player_id;
        public string color;
        public string state;
        public int path_position;
        public int home_step;
        public int progress;
    }

    [Serializable]
    public class PlayerDto
    {
        public string user_id;
        public string username;
        public string color;
        public List<TokenDto> tokens;
    }

    [Serializable]
    public class GameStateDto
    {
        public string match_id;
        public string status;
        public string[] colors;
        public string[] turn_order;
        public int current_turn_index;
        public string current_turn;
        public int die_value;
        public int consecutive_sixes;
        public string[] winner_order;
        public List<PlayerDto> players;
    }

    [Serializable]
    public class WsMessageIn
    {
        public string event_type;
        public string action;
        public string current_turn;
        public WsActionResult result;
        public GameStateDto game_state;
        public int value;
        public string[] winners;
        public string error;
    }

    [Serializable]
    public class WsMessageOut
    {
        public string action_type;
        public WsPayload payload;
    }

    [Serializable]
    public class WsPayload
    {
        public string room_id;
        public string username;
        public int token_id;
    }

    [Serializable]
    public class WsActionResult
    {
        public bool ok;
        public string error;
        public int value;
        public bool extra_turn;
        public bool turn_passed;
        public bool three_sixes;
        public bool no_moves;
        public bool game_over;
        public string winner;
        public List<ValidMoveDto> valid_moves;
        public List<CapturedTokenDto> captured;
    }

    [Serializable]
    public class ValidMoveDto
    {
        public int token_id;
        public int new_progress;
    }

    [Serializable]
    public class CapturedTokenDto
    {
        public int token_id;
        public string player_id;
        public string color;
        public int path_position;
    }
}
