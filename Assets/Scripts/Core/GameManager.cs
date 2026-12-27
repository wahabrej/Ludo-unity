using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using LudoTournament.Core;
using LudoTournament.Models;
using LudoTournament.Logic;
using LudoTournament.Network;
using LudoTournament.UI;
using LudoTournament.Utils;

namespace LudoTournament
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("References")]
        public LudoNetworkManager networkManager;
        public NetworkGameBridge networkBridge;
        public TurnManager turnManager;
        public TokenAnimator tokenAnimator;
        public Dice dice;
        public GameObject tokenPrefab;
        public Transform boardRoot;

        [Header("UI")]
        public GameHUD gameHUD;
        public ResultUI resultUI;

        private Dictionary<string, Player> _players = new Dictionary<string, Player>();
        private Dictionary<int, Token> _tokenViews = new Dictionary<int, Token>();
        private string _localUserId;
        private bool _isMyTurn;
        private bool _moving;
        private int? _currentDie;
        private int _displayedDiceValue = -1;
        private string _rollFeedback;

        public bool CanRoll => _isMyTurn && !_moving && _currentDie == null;
        public int DisplayedDiceValue => _displayedDiceValue;
        public string RollFeedback => _rollFeedback;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (networkManager == null) networkManager = FindObjectOfType<LudoNetworkManager>();
            if (networkBridge == null) networkBridge = FindObjectOfType<NetworkGameBridge>();
            if (turnManager == null) turnManager = FindObjectOfType<TurnManager>();
            if (tokenAnimator == null) tokenAnimator = FindObjectOfType<TokenAnimator>();
            if (dice == null) dice = FindObjectOfType<Dice>();

            if (gameHUD != null && gameHUD.rollButton != null)
                gameHUD.rollButton.onClick.AddListener(OnRollClicked);
        }

        private void Start()
        {
            if (gameHUD != null) gameHUD.SetRollInteractable(false);
            if (resultUI != null) resultUI.gameObject.SetActive(false);
        }

        public void ConnectToMatch(string matchId, string username, string userId)
        {
            _localUserId = userId;
            networkManager.wsUrl = Constants.BackendUrl;
            _ = networkManager.Connect(matchId, username);
        }

        public void ApplyServerState(Models.GameStateDto state)
        {
            _players.Clear();
            _tokenViews.Clear();

            if (boardRoot != null)
            {
                foreach (Transform child in boardRoot)
                {
                    Destroy(child.gameObject);
                }
            }

            foreach (Models.PlayerDto pdto in state.players)
            {
                Player player = new Player
                {
                    userId = pdto.user_id,
                    username = pdto.username,
                    color = pdto.color
                };

                foreach (Models.TokenDto tdto in pdto.tokens)
                {
                    Token token = new Token
                    {
                        tokenId = tdto.token_id,
                        playerId = tdto.player_id,
                        color = tdto.color,
                        progress = tdto.state == "base" ? (int?)null : tdto.progress,
                        view = SpawnTokenView(tdto, player.color)
                    };
                    player.tokens.Add(token);
                }

                _players[player.userId] = player;
            }

            string currentTurn = state.current_turn;
            int? die = state.die_value > 0 ? state.die_value : (int?)null;
            _currentDie = die;
            _displayedDiceValue = die ?? -1;
            _rollFeedback = null;
            _moving = false;
            turnManager?.SetTurn(currentTurn, die);
            _isMyTurn = currentTurn == _localUserId;
            if (_displayedDiceValue > 0)
                dice?.SetValue(_displayedDiceValue);
            else
                dice?.Hide();
            UpdateTurnUI(currentTurn, die);
            UpdateDiceUI(die);
            SetUIInteractable(CanRoll);

            if (!string.IsNullOrEmpty(state.status) && state.status == "game_over")
            {
                ShowResult(state.winner_order);
            }
        }

        private Transform SpawnTokenView(Models.TokenDto tdto, string color)
        {
            if (tokenPrefab == null) return null;

            GameObject go = Instantiate(tokenPrefab, boardRoot != null ? boardRoot : transform);
            go.SetActive(true);

            TokenView view = go.GetComponent<TokenView>();
            if (view == null) view = go.AddComponent<TokenView>();
            view.tokenId = tdto.token_id;
            view.color = color;
            SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
            if (renderer != null)
                renderer.color = GetTokenColor(color);

            Vector3 pos = ComputePosition(tdto);
            go.transform.position = pos;

            _tokenViews[tdto.token_id] = new Token { tokenId = tdto.token_id, view = go.transform };

            return go.transform;
        }

        private static Color GetTokenColor(string color)
        {
            switch (color)
            {
                case "red": return new Color(0.941f, 0.086f, 0.125f);
                case "green": return new Color(0.071f, 0.722f, 0.247f);
                case "yellow": return new Color(1f, 0.831f, 0f);
                case "blue": return new Color(0.086f, 0.514f, 0.910f);
                default: return Color.white;
            }
        }

        private Vector3 ComputePosition(Models.TokenDto tdto)
        {
            string color = tdto.color;
            if (tdto.state == "base") return BoardPath.GetBasePosition(color, tdto.token_id);
            if (tdto.state == "finished") return BoardPath.GetFinishedPosition();
            if (tdto.state == "home_column")
            {
                return BoardPath.GetHomePosition(color, tdto.home_step);
            }

            int start = Constants.GetStartCell(color);
            int pathPos = (start + tdto.progress) % Constants.MainPathLength;
            return BoardPath.GetPathPosition(pathPos);
        }

        public void OnRollClicked()
        {
            if (!CanRoll) return;
            _rollFeedback = "Rolling dice...";
            networkBridge?.RequestRollDice();
            _moving = true;
            SetUIInteractable(false);
        }

        public void OnTokenClicked(int tokenId)
        {
            if (!_isMyTurn || _moving || _currentDie == null) return;
            _rollFeedback = "Moving token...";
            networkBridge?.RequestMoveToken(tokenId);
            _moving = true;
            SetUIInteractable(false);
        }

        public void OnDiceResult(int value, bool noMoves = false)
        {
            _displayedDiceValue = value;
            _currentDie = !noMoves && value >= 1 && value <= 6 ? value : (int?)null;
            _rollFeedback = noMoves
                ? (_isMyTurn ? "No token can move. Roll again." : "No token can move; turn passed.")
                : (value >= 1 && value <= 6 ? "Choose a token to move." : null);
            dice?.SetValue(value);
            UpdateDiceUI(value);
            if (turnManager != null)
                turnManager.SetTurn(turnManager.currentTurnUserId, _currentDie);
            _moving = false;
            SetUIInteractable(CanRoll);
        }

        public void OnTurnChanged(string userId)
        {
            _isMyTurn = userId == _localUserId;
            _currentDie = null;
            _displayedDiceValue = -1;
            _rollFeedback = null;
            _moving = false;
            turnManager?.SetTurn(userId, null);
            UpdateTurnUI(userId, null);
            UpdateDiceUI(-1);
            dice?.Hide();
            SetUIInteractable(CanRoll);
        }

        public void OnTokenCaptured(object captured)
        {
            StartCoroutine(HandleCaptureRoutine(captured));
        }

        private IEnumerator HandleCaptureRoutine(object captured)
        {
            yield return new WaitForSeconds(0.3f);
        }

        public void OnGameOver(string[] winners)
        {
            _moving = false;
            _currentDie = null;
            SetUIInteractable(false);
            ShowResult(winners);
        }

        public void OnNetworkDisconnected()
        {
            _moving = false;
            _currentDie = null;
            turnManager?.SetTurn(null, null);
            UpdateTurnUI("disconnected", null);
            SetUIInteractable(false);
        }

        private void UpdateTurnUI(string userId, int? die)
        {
            string name = userId;
            foreach (Player p in _players.Values)
            {
                if (p.userId == userId) name = p.username;
            }
            string suffix = (die != null && die != -1 ? " (dice: " + die + ")" : "");
            string text = "Turn: " + name + suffix;
            if (gameHUD != null) gameHUD.SetTurn(text);
        }

        private void UpdateDiceUI(int? value)
        {
            if (gameHUD != null) gameHUD.SetDice(value == null || value == -1 ? -1 : value.Value);
        }

        private void SetUIInteractable(bool interactable)
        {
            if (gameHUD != null) gameHUD.SetRollInteractable(interactable);
        }

        private void ShowResult(string[] winners)
        {
            if (resultUI == null) return;
            resultUI.gameObject.SetActive(true);
            resultUI.Show(winners);
        }

        public void MoveTokenView(int tokenId, Models.TokenDto updatedDto)
        {
            if (!_tokenViews.TryGetValue(tokenId, out Token token)) return;
            if (token.view == null) return;

            Vector3 end = ComputePosition(updatedDto);
            StartCoroutine(tokenAnimator.MoveTo(token.view, end, null));
        }
    }

    public class TokenView : MonoBehaviour
    {
        public int tokenId;
        public string color;

        private void OnMouseDown()
        {
            GameManager.Instance?.OnTokenClicked(tokenId);
        }
    }
}
