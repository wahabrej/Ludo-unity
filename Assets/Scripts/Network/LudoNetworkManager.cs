using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NativeWebSocket;
using UnityEngine;
using LudoTournament.Models;
using LudoTournament.Utils;

namespace LudoTournament.Network
{
    public class LudoNetworkManager : MonoBehaviour
    {
        public static LudoNetworkManager Instance { get; private set; }

        public string wsUrl = "ws://localhost:8000";
        public string matchId = "match1";
        public string username = "Player";

        private WebSocket _websocket;
        private bool _isConnected;
        private readonly Queue<Action> _mainThreadQueue = new Queue<Action>();

        public event Action OnConnected;
        public event Action<string> OnMessageReceived;
        public event Action<string> OnErrorOccurred;
        public event Action OnDisconnected;

        public bool IsConnected => _isConnected;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            lock (_mainThreadQueue)
            {
                while (_mainThreadQueue.Count > 0)
                {
                    _mainThreadQueue.Dequeue()();
                }
            }
        }

        public async Task Connect(string matchId, string username)
        {
            this.matchId = matchId;
            this.username = username;
            string url = $"{wsUrl}/ws/match/{matchId}?username={UnityEngine.Networking.UnityWebRequest.EscapeURL(username)}";

            _websocket = new WebSocket(url);

            _websocket.OnOpen += () =>
            {
                _isConnected = true;
                _mainThreadQueue.Enqueue(() => OnConnected?.Invoke());
            };

            _websocket.OnMessage += (bytes) =>
            {
                string msg = System.Text.Encoding.UTF8.GetString(bytes);
                _mainThreadQueue.Enqueue(() => OnMessageReceived?.Invoke(msg));
            };

            _websocket.OnError += (e) =>
            {
                _mainThreadQueue.Enqueue(() => OnErrorOccurred?.Invoke(e));
            };

            _websocket.OnClose += (e) =>
            {
                _isConnected = false;
                _mainThreadQueue.Enqueue(() => OnDisconnected?.Invoke());
            };

            await _websocket.Connect();
        }

        public async Task Send(string actionType, Models.WsPayload payload)
        {
            if (!_isConnected || _websocket == null) return;

            Models.WsMessageOut msg = new Models.WsMessageOut
            {
                action_type = actionType,
                payload = payload
            };

            string json = Utils.JsonHelper.ToJson(msg);
            await _websocket.SendText(json);
        }

        public async Task JoinRoom()
        {
            await Send(WebSocketEvents.JoinRoom, new Models.WsPayload { room_id = matchId, username = username });
        }

        public async Task RollDice()
        {
            await Send(WebSocketEvents.RollDice, new Models.WsPayload());
        }

        public async Task MoveToken(int tokenId)
        {
            await Send(WebSocketEvents.MoveToken, new Models.WsPayload { token_id = tokenId });
        }

        public async Task Disconnect()
        {
            if (_websocket != null)
            {
                await _websocket.Close();
                _isConnected = false;
            }
        }

        private void OnApplicationQuit()
        {
            _ = Disconnect();
        }
    }
}
