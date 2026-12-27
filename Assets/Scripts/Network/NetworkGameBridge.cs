using System;
using System.Collections.Generic;
using UnityEngine;
using LudoTournament.Models;
using LudoTournament.Utils;
using LudoTournament.Network;

namespace LudoTournament.Network
{
    public class NetworkGameBridge : MonoBehaviour
    {
        public GameManager gameManager;

        private void Awake()
        {
            if (gameManager == null)
            {
                gameManager = FindObjectOfType<GameManager>();
            }
        }

        private void OnEnable()
        {
            if (LudoNetworkManager.Instance != null)
            {
                LudoNetworkManager.Instance.OnConnected += HandleConnected;
                LudoNetworkManager.Instance.OnMessageReceived += HandleMessage;
                LudoNetworkManager.Instance.OnErrorOccurred += HandleError;
                LudoNetworkManager.Instance.OnDisconnected += HandleDisconnected;
            }
        }

        private void OnDisable()
        {
            if (LudoNetworkManager.Instance != null)
            {
                LudoNetworkManager.Instance.OnConnected -= HandleConnected;
                LudoNetworkManager.Instance.OnMessageReceived -= HandleMessage;
                LudoNetworkManager.Instance.OnErrorOccurred -= HandleError;
                LudoNetworkManager.Instance.OnDisconnected -= HandleDisconnected;
            }
        }

        private void HandleConnected()
        {
            Debug.Log("[Network] Connected to match server");
            LudoNetworkManager.Instance.JoinRoom();
        }

        private void HandleMessage(string json)
        {
            try
            {
                Models.WsMessageIn msg = Utils.JsonHelper.FromJson<Models.WsMessageIn>(json);

                switch (msg.event_type)
                {
                    case WebSocketEvents.StateUpdate:
                        HandleStateUpdate(msg.game_state);
                        if (msg.action == WebSocketEvents.RollDice && msg.result != null && msg.result.value > 0)
                            HandleDiceResult(msg.result.value, msg.result.no_moves);
                        break;
                    case WebSocketEvents.DiceResult:
                        HandleDiceResult(msg.value);
                        break;
                    case WebSocketEvents.TurnChanged:
                        HandleTurnChanged(msg);
                        break;
                    case WebSocketEvents.TokenCaptured:
                        HandleTokenCaptured();
                        break;
                    case WebSocketEvents.GameOver:
                        HandleGameOver(msg.winners);
                        break;
                    case WebSocketEvents.Error:
                        Debug.LogError("[Network] Server error: " + msg.error);
                        break;
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[Network] Failed to parse message: " + e.Message + " | JSON: " + json);
            }
        }

        private void HandleError(string err)
        {
            Debug.LogError("[Network] WebSocket error: " + err);
        }

        private void HandleDisconnected()
        {
            Debug.LogWarning("[Network] Disconnected from server");
            gameManager?.OnNetworkDisconnected();
        }

        private void HandleStateUpdate(Models.GameStateDto state)
        {
            gameManager?.ApplyServerState(state);
        }

        private void HandleDiceResult(int value)
        {
            gameManager?.OnDiceResult(value);
        }

        private void HandleDiceResult(int value, bool noMoves)
        {
            gameManager?.OnDiceResult(value, noMoves);
        }

        private void HandleTurnChanged(Models.WsMessageIn msg)
        {
            gameManager?.OnTurnChanged(msg.current_turn);
        }

        private void HandleTokenCaptured()
        {
            gameManager?.OnTokenCaptured(null);
        }

        private void HandleGameOver(string[] winners)
        {
            gameManager?.OnGameOver(winners);
        }

        public void RequestRollDice()
        {
            LudoNetworkManager.Instance?.RollDice();
        }

        public void RequestMoveToken(int tokenId)
        {
            LudoNetworkManager.Instance?.MoveToken(tokenId);
        }
    }
}
