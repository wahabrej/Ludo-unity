using LudoTournament;
using LudoTournament.Core;
using LudoTournament.Logic;
using LudoTournament.Models;
using LudoTournament.Network;
using LudoTournament.Utils;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LudoTournament.UI
{
    public sealed class LudoSceneBootstrapper : MonoBehaviour
    {
        private static readonly Color BoardColor = new Color(0.95f, 0.94f, 0.88f);
        private static readonly Color TrackColor = new Color(0.98f, 0.98f, 0.94f);

        private string _username = "Player";
        private string _matchId = "match1";
        private string _status = "Start the backend, then connect to a match.";
        private GameManager _gameManager;
        private LudoNetworkManager _networkManager;
        private TurnManager _turnManager;
        private Sprite _squareSprite;
        private Sprite _circleSprite;
        private Texture2D _panelTexture;
        private GUIStyle _panelStyle;
        private GUIStyle _headingStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _buttonStyle;
        private static readonly Color GridLineColor = new Color(0.22f, 0.24f, 0.25f);
        private Sprite _starSprite;
        private Sprite _arrowLeftSprite;
        private Sprite _arrowRightSprite;
        private Sprite _arrowUpSprite;
        private Sprite _arrowDownSprite;
        private readonly Sprite[] _triangleSprites = new Sprite[4];
        private enum TriangleDirection { Up, Down, Left, Right }
        private delegate void SymbolPainter(Texture2D texture);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateForSampleScene()
        {
            if (SceneManager.GetActiveScene().name != "SampleScene")
                return;
            if (FindObjectOfType<LudoSceneBootstrapper>() != null)
                return;

            new GameObject(nameof(LudoSceneBootstrapper)).AddComponent<LudoSceneBootstrapper>();
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            CreateSprites();
            ConfigureCamera();
            BuildBoard();
            _networkManager.OnConnected += HandleConnected;
            _networkManager.OnErrorOccurred += HandleNetworkError;
            _networkManager.OnDisconnected += HandleDisconnected;
        }

        private void OnDestroy()
        {
            if (_networkManager != null)
            {
                _networkManager.OnConnected -= HandleConnected;
                _networkManager.OnErrorOccurred -= HandleNetworkError;
                _networkManager.OnDisconnected -= HandleDisconnected;
            }

            if (_squareSprite != null) Destroy(_squareSprite);
            if (_circleSprite != null) Destroy(_circleSprite);
            if (_panelTexture != null) Destroy(_panelTexture);
        }

        private void CreateSprites()
        {
            Texture2D squareTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            squareTexture.SetPixel(0, 0, Color.white);
            squareTexture.Apply();
            squareTexture.hideFlags = HideFlags.DontSave;
            _squareSprite = Sprite.Create(squareTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            _squareSprite.hideFlags = HideFlags.DontSave;

            const int size = 32;
            Texture2D circleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    circleTexture.SetPixel(x, y, dx * dx + dy * dy <= 1f ? Color.white : Color.clear);
                }
            }
            circleTexture.Apply();
            circleTexture.hideFlags = HideFlags.DontSave;
            _circleSprite = Sprite.Create(circleTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _circleSprite.hideFlags = HideFlags.DontSave;

            _starSprite = CreateSymbolSprite("Star", DrawStar);
            _arrowLeftSprite = CreateSymbolSprite("ArrowLeft", texture => DrawArrow(texture, -1, 0));
            _arrowRightSprite = CreateSymbolSprite("ArrowRight", texture => DrawArrow(texture, 1, 0));
            _arrowUpSprite = CreateSymbolSprite("ArrowUp", texture => DrawArrow(texture, 0, 1));
            _arrowDownSprite = CreateSymbolSprite("ArrowDown", texture => DrawArrow(texture, 0, -1));

            _triangleSprites[0] = CreateSymbolSprite("TriangleRed", texture => DrawTriangle(texture, TriangleDirection.Down));
            _triangleSprites[1] = CreateSymbolSprite("TriangleBlue", texture => DrawTriangle(texture, TriangleDirection.Left));
            _triangleSprites[2] = CreateSymbolSprite("TriangleYellow", texture => DrawTriangle(texture, TriangleDirection.Up));
            _triangleSprites[3] = CreateSymbolSprite("TriangleGreen", texture => DrawTriangle(texture, TriangleDirection.Right));
        }

        private void ConfigureCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                Debug.LogError("SampleScene needs a Main Camera to display the Ludo board.");
                enabled = false;
                return;
            }

            camera.orthographic = true;
            camera.orthographicSize = 7.9f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.backgroundColor = new Color(0.055f, 0.07f, 0.12f);
        }

        private void BuildBoard()
        {
            Transform root = new GameObject("Ludo Board").transform;

            CreateSquare(root, "Board", Vector3.zero, 15f, GridLineColor, 0);

            // White 15x15 track grid with fine dark lines.
            for (int row = 0; row < 15; row++)
            {
                for (int col = 0; col < 15; col++)
                {
                    Vector3 pos = GridPosition(col, row);
                    CreateSquare(root, "Grid " + col + "x" + row, pos, 0.965f,
                        new Color(0.995f, 0.995f, 0.985f), 1);
                }
            }

            CreateRoundedBase(root, "Red Base", GridPosition(3, 11), 6f,
                new Color(0.941f, 0.086f, 0.125f));
            CreateRoundedBase(root, "Blue Base", GridPosition(11, 11), 6f,
                new Color(0.086f, 0.514f, 0.910f));
            CreateRoundedBase(root, "Green Base", GridPosition(3, 3), 6f,
                new Color(0.071f, 0.722f, 0.247f));
            CreateRoundedBase(root, "Yellow Base", GridPosition(11, 3), 6f,
                new Color(1f, 0.831f, 0f));

            // Colored home lanes and safe-cell symbols.
            Color red = new Color(0.941f, 0.086f, 0.125f);
            Color blue = new Color(0.086f, 0.514f, 0.910f);
            Color green = new Color(0.071f, 0.722f, 0.247f);
            Color yellow = new Color(1f, 0.831f, 0f);

            for (int i = 1; i <= 6; i++)
            {
                CreateSquare(root, "Red Lane " + i, GridPosition(7, 7 + i), 0.965f, red, 2);
                CreateSquare(root, "Yellow Lane " + i, GridPosition(7, 7 - i), 0.965f, yellow, 2);
                CreateSquare(root, "Green Lane " + i, GridPosition(7 - i, 7), 0.965f, green, 2);
                CreateSquare(root, "Blue Lane " + i, GridPosition(7 + i, 7), 0.965f, blue, 2);
            }

            CreateSymbol(root, "Safe 0", _starSprite, GridPosition(6, 13), 0.72f, 5);
            CreateSymbol(root, "Safe 8", _starSprite, GridPosition(1, 6), 0.72f, 5);
            CreateSymbol(root, "Safe 13", _starSprite, GridPosition(1, 8), 0.72f, 5);
            CreateSymbol(root, "Safe 21", _starSprite, GridPosition(6, 1), 0.72f, 5);
            CreateSymbol(root, "Safe 26", _starSprite, GridPosition(8, 1), 0.72f, 5);
            CreateSymbol(root, "Safe 34", _starSprite, GridPosition(13, 8), 0.72f, 5);
            CreateSymbol(root, "Safe 39", _starSprite, GridPosition(13, 6), 0.72f, 5);
            CreateSymbol(root, "Safe 47", _starSprite, GridPosition(8, 13), 0.72f, 5);

            CreateSymbol(root, "Red Starting Arrow", _arrowDownSprite, GridPosition(7, 8), 0.72f, 6);
            CreateSymbol(root, "Green Starting Arrow", _arrowRightSprite, GridPosition(6, 7), 0.72f, 6);
            CreateSymbol(root, "Yellow Starting Arrow", _arrowUpSprite, GridPosition(7, 6), 0.72f, 6);
            CreateSymbol(root, "Blue Starting Arrow", _arrowLeftSprite, GridPosition(8, 7), 0.72f, 6);

            CreateCenter(root);

            Transform tokensRoot = new GameObject("Board Tokens").transform;
            tokensRoot.SetParent(root, false);
            CreateTokenTemplate(tokensRoot);
        }

        private static Vector3 GridPosition(int col, int row)
        {
            return new Vector3(col - 7f, row - 7f, 0f);
        }

        private void CreateRoundedBase(Transform root, string name, Vector2 center, float size, Color color)
        {
            const int textureSize = 256;
            Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    float nx = (x + 0.5f) / textureSize * 2f - 1f;
                    float ny = (y + 0.5f) / textureSize * 2f - 1f;

                    bool inOuter = RoundedRectContains(nx, ny, 0.96f);
                    bool inInner = RoundedRectContains(nx, ny, 0.68f);
                    texture.SetPixel(x, y, inInner ? Color.white : (inOuter ? color : Color.clear));
                }
            }
            texture.Apply();
            texture.hideFlags = HideFlags.DontSave;

            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, textureSize, textureSize),
                new Vector2(0.5f, 0.5f), textureSize / size);
            sprite.hideFlags = HideFlags.DontSave;

            GameObject baseObject = new GameObject(name);
            baseObject.transform.SetParent(root, false);
            baseObject.transform.localPosition = center;
            baseObject.transform.localScale = Vector3.one;
            SpriteRenderer renderer = baseObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 3;

            Vector2[] offsets =
            {
                new Vector2(-1.15f, -1.15f),
                new Vector2(1.15f, -1.15f),
                new Vector2(-1.15f, 1.15f),
                new Vector2(1.15f, 1.15f)
            };
            for (int i = 0; i < offsets.Length; i++)
                CreateCircle(root, name + " Start " + i, center + offsets[i], 1.25f, color, 4);
        }

        private static bool RoundedRectContains(float x, float y, float halfExtent)
        {
            float radius = 0.18f;
            float ax = Mathf.Abs(x);
            float ay = Mathf.Abs(y);
            if (ax <= halfExtent - radius || ay <= halfExtent - radius)
                return ax <= halfExtent && ay <= halfExtent;
            float cx = ax - (halfExtent - radius);
            float cy = ay - (halfExtent - radius);
            return cx * cx + cy * cy <= radius * radius;
        }

        private void CreateCenter(Transform root)
        {
            CreateTriangle(root, "Center Red", _triangleSprites[0], new Vector3(0f, 0.75f, 0f),
                new Vector2(3f, 1.5f), new Color(0.941f, 0.086f, 0.125f));
            CreateTriangle(root, "Center Blue", _triangleSprites[1], new Vector3(0.75f, 0f, 0f),
                new Vector2(1.5f, 3f), new Color(0.086f, 0.514f, 0.910f));
            CreateTriangle(root, "Center Green", _triangleSprites[3], new Vector3(-0.75f, 0f, 0f),
                new Vector2(1.5f, 3f), new Color(0.071f, 0.722f, 0.247f));
            CreateTriangle(root, "Center Yellow", _triangleSprites[2], new Vector3(0f, -0.75f, 0f),
                new Vector2(3f, 1.5f), new Color(1f, 0.831f, 0f));
        }

        private void CreateTriangle(Transform root, string name, Sprite sprite, Vector3 position,
            Vector2 scale, Color color)
        {
            GameObject triangle = new GameObject(name);
            triangle.transform.SetParent(root, false);
            triangle.transform.localPosition = position;
            triangle.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            SpriteRenderer renderer = triangle.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = 4;
        }

        private void CreateSymbol(Transform root, string name, Sprite sprite, Vector3 position, float size, int order)
        {
            GameObject symbol = new GameObject(name);
            symbol.transform.SetParent(root, false);
            symbol.transform.localPosition = position;
            symbol.transform.localScale = Vector3.one * size;
            SpriteRenderer renderer = symbol.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = Color.white;
            renderer.sortingOrder = order;
        }

        private Sprite CreateSymbolSprite(string name, SymbolPainter painter)
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    texture.SetPixel(x, y, Color.clear);
            painter(texture);
            texture.Apply();
            texture.hideFlags = HideFlags.DontSave;
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), size);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private static void DrawStar(Texture2D texture)
        {
            Vector2[] points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = (i * 36f - 90f) * Mathf.Deg2Rad;
                float radius = i % 2 == 0 ? 27f : 12f;
                points[i] = new Vector2(32f + Mathf.Cos(angle) * radius, 32f + Mathf.Sin(angle) * radius);
            }
            FillPolygon(texture, points, Color.black);

            Vector2[] inner = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = (i * 36f - 90f) * Mathf.Deg2Rad;
                float radius = i % 2 == 0 ? 21f : 8f;
                inner[i] = new Vector2(32f + Mathf.Cos(angle) * radius, 32f + Mathf.Sin(angle) * radius);
            }
            FillPolygon(texture, inner, Color.white);
        }

        private static void DrawArrow(Texture2D texture, int dx, int dy)
        {
            Vector2[] points;
            if (dx != 0)
            {
                float dir = dx;
                points = new[]
                {
                    new Vector2(32f - dir * 24f, 32f - 11f),
                    new Vector2(32f - dir * 24f, 32f + 11f),
                    new Vector2(32f - dir * 5f, 32f + 11f),
                    new Vector2(32f - dir * 5f, 32f + 24f),
                    new Vector2(32f + dir * 24f, 32f),
                    new Vector2(32f - dir * 5f, 32f - 24f),
                    new Vector2(32f - dir * 5f, 32f - 11f)
                };
            }
            else
            {
                float dir = dy;
                points = new[]
                {
                    new Vector2(32f - 11f, 32f - dir * 24f),
                    new Vector2(32f + 11f, 32f - dir * 24f),
                    new Vector2(32f + 11f, 32f - dir * 5f),
                    new Vector2(32f + 24f, 32f - dir * 5f),
                    new Vector2(32f, 32f + dir * 24f),
                    new Vector2(32f - 24f, 32f - dir * 5f),
                    new Vector2(32f - 11f, 32f - dir * 5f)
                };
            }
            FillPolygon(texture, points, Color.black);
        }

        private static void DrawTriangle(Texture2D texture, TriangleDirection direction)
        {
            Vector2[] points;
            switch (direction)
            {
                case TriangleDirection.Up:
                    points = new[] { new Vector2(32f, 62f), new Vector2(2f, 2f), new Vector2(62f, 2f) };
                    break;
                case TriangleDirection.Down:
                    points = new[] { new Vector2(32f, 2f), new Vector2(2f, 62f), new Vector2(62f, 62f) };
                    break;
                case TriangleDirection.Left:
                    points = new[] { new Vector2(2f, 32f), new Vector2(62f, 2f), new Vector2(62f, 62f) };
                    break;
                default:
                    points = new[] { new Vector2(62f, 32f), new Vector2(2f, 2f), new Vector2(2f, 62f) };
                    break;
            }
            FillPolygon(texture, points, Color.white);
        }

        private static void FillPolygon(Texture2D texture, Vector2[] polygon, Color color)
        {
            for (int y = 0; y < texture.height; y++)
            {
                for (int x = 0; x < texture.width; x++)
                {
                    bool inside = false;
                    for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
                    {
                        Vector2 pi = polygon[i];
                        Vector2 pj = polygon[j];
                        if ((pi.y > y) != (pj.y > y) &&
                            x < (pj.x - pi.x) * (y - pi.y) / (pj.y - pi.y) + pi.x)
                            inside = !inside;
                    }
                    if (inside) texture.SetPixel(x, y, color);
                }
            }
        }

        private void CreateBase(Transform root, string name, Vector2 center, Color color)
        {
            CreateSquare(root, name, center, 4.2f, color, 1);
            Vector2[] offsets =
            {
                new Vector2(-0.75f, -0.75f),
                new Vector2(0.75f, -0.75f),
                new Vector2(-0.75f, 0.75f),
                new Vector2(0.75f, 0.75f)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                CreateCircle(root, name + " Start " + i, center + offsets[i], 0.65f, TrackColor, 3);
            }
        }

        private void CreateHomePath(Transform root, string name, string colorName, Color color)
        {
            for (int i = 0; i < Constants.HomeColumnCells; i++)
                CreateSquare(root, name + " " + i, BoardPath.GetHomePosition(colorName, i), 0.78f, color, 3);
        }

        private void CreateTokenTemplate(Transform parent)
        {
            GameObject template = new GameObject("Token Template");
            template.transform.SetParent(transform, false);
            SpriteRenderer renderer = template.AddComponent<SpriteRenderer>();
            renderer.sprite = _circleSprite;
            renderer.sortingOrder = 10;
            template.transform.localScale = Vector3.one * 0.62f;
            template.AddComponent<CircleCollider2D>();
            template.SetActive(false);

            _networkManager = new GameObject("Ludo Network Manager").AddComponent<LudoNetworkManager>();
            _turnManager = new GameObject("Turn Manager").AddComponent<TurnManager>();
            TokenAnimator animator = new GameObject("Token Animator").AddComponent<TokenAnimator>();
            Dice dice = new GameObject("Dice").AddComponent<Dice>();
            _gameManager = new GameObject("Game Manager").AddComponent<GameManager>();
            _gameManager.networkManager = _networkManager;
            _gameManager.turnManager = _turnManager;
            _gameManager.tokenAnimator = animator;
            _gameManager.dice = dice;
            _gameManager.boardRoot = parent;
            _gameManager.tokenPrefab = template;

            NetworkGameBridge bridge = new GameObject("Network Game Bridge").AddComponent<NetworkGameBridge>();
            bridge.gameManager = _gameManager;
            _gameManager.networkBridge = bridge;
        }

        private void CreateSquare(Transform parent, string name, Vector3 position, float size, Color color, int order)
        {
            GameObject tile = new GameObject(name);
            tile.transform.SetParent(parent, false);
            tile.transform.localPosition = position;
            tile.transform.localScale = new Vector3(size, size, 1f);
            SpriteRenderer renderer = tile.AddComponent<SpriteRenderer>();
            renderer.sprite = _squareSprite;
            renderer.color = color;
            renderer.sortingOrder = order;
        }

        private void CreateCircle(Transform parent, string name, Vector3 position, float size, Color color, int order)
        {
            GameObject marker = new GameObject(name);
            marker.transform.SetParent(parent, false);
            marker.transform.localPosition = position;
            marker.transform.localScale = new Vector3(size, size, 1f);
            SpriteRenderer renderer = marker.AddComponent<SpriteRenderer>();
            renderer.sprite = _circleSprite;
            renderer.color = color;
            renderer.sortingOrder = order;
        }

        private static Color SafeCellColor(int index)
        {
            switch (index)
            {
                case Constants.SafeCell0: return new Color(0.84f, 0.22f, 0.20f);
                case Constants.SafeCell2: return new Color(0.16f, 0.62f, 0.32f);
                case Constants.SafeCell4: return new Color(0.95f, 0.72f, 0.12f);
                case Constants.SafeCell6: return new Color(0.20f, 0.40f, 0.82f);
                default: return new Color(0.82f, 0.82f, 0.76f);
            }
        }

        private void HandleConnected()
        {
            _status = "Connected to match server.";
        }

        private void HandleNetworkError(string error)
        {
            _status = "Connection failed: " + error;
        }

        private void HandleDisconnected()
        {
            _status = "Disconnected from the match server.";
        }

        private void OnGUI()
        {
            EnsureStyles();

            bool connected = _networkManager != null && _networkManager.IsConnected;
            if (connected)
            {
                GUI.enabled = _gameManager != null && _gameManager.CanRoll;
                GUIStyle diceButtonStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 14,
                    fixedWidth = 86f,
                    fixedHeight = 86f
                };
                Rect diceButton = new Rect(Screen.width - 102f, Screen.height - 102f, 86f, 86f);
                if (GUI.Button(diceButton, "ROLL", diceButtonStyle))
                    _gameManager.OnRollClicked();
                GUI.enabled = true;
                return;
            }

            float width = Mathf.Min(310f, Screen.width - 32f);
            float panelHeight = 360f;
            GUILayout.BeginArea(new Rect(16f, 16f, width, panelHeight), _panelStyle);
            GUILayout.Label("LUDO TOURNAMENT", _headingStyle);
            GUILayout.Space(8f);

            if (!connected)
            {
                GUILayout.Label("Username", _labelStyle);
                _username = GUILayout.TextField(_username, 24);
                GUILayout.Space(4f);
                GUILayout.Label("Match ID", _labelStyle);
                _matchId = GUILayout.TextField(_matchId, 48);
                GUILayout.Space(8f);

                if (GUILayout.Button("Connect", _buttonStyle))
                {
                    _status = "Connecting to " + Constants.BackendUrl + "...";
                    _gameManager.ConnectToMatch(
                        string.IsNullOrWhiteSpace(_matchId) ? "match1" : _matchId.Trim(),
                        string.IsNullOrWhiteSpace(_username) ? "Player" : _username.Trim(),
                        string.IsNullOrWhiteSpace(_username) ? "Player" : _username.Trim());
                }
            }

            GUI.enabled = connected && _gameManager != null && _gameManager.CanRoll;
            if (GUILayout.Button("Roll Dice", _buttonStyle))
                _gameManager.OnRollClicked();
            GUI.enabled = true;

            GUILayout.Space(6f);
            GUILayout.Label(_status, _labelStyle);
            if (_turnManager != null)
            {
                string turn = string.IsNullOrEmpty(_turnManager.currentTurnUserId)
                    ? "Turn: waiting for players"
                    : "Turn: " + _turnManager.currentTurnUserId;
                GUILayout.Label(turn, _labelStyle);
                GUILayout.Label(_gameManager.DisplayedDiceValue < 1
                    ? "Dice: -"
                    : "Dice: " + _gameManager.DisplayedDiceValue, _labelStyle);
                if (!string.IsNullOrEmpty(_gameManager.RollFeedback))
                    GUILayout.Label(_gameManager.RollFeedback, _labelStyle);
            }
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_panelStyle != null)
                return;

            _panelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _panelTexture.SetPixel(0, 0, new Color(0.06f, 0.09f, 0.14f, 0.96f));
            _panelTexture.Apply();
            _panelTexture.hideFlags = HideFlags.DontSave;

            _panelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _panelTexture },
                padding = new RectOffset(14, 14, 14, 14)
            };
            _headingStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                wordWrap = true,
                normal = { textColor = new Color(0.87f, 0.9f, 0.94f) }
            };
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15,
                fixedHeight = 34
            };
        }
    }
}
