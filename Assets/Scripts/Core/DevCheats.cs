using Poker_Card;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Core
{
    // 개발자 치트. 게임이 시작될 때 스스로 하나 만들어지고 씬이 바뀌어도 남는다(GameAudio와 같은 방식).
    // 빌드에서도 동작하며, Ctrl+Shift+=(백스페이스 왼쪽 키)로 개발자 모드를 켜야 F1~F8이 듣는다.
    // 키는 나 → 상대 → 진행 순서다. F3(상대 HP 최대)·F6(리롤 무제한)·F7(족보 선택)·F8(효과 카드 다시 뽑기)은
    // 연습 전투에서만 쓸 수 있다. 에디터에서 전투 씬만 바로 실행한 경우도 허용한다.
    public class DevCheats : MonoBehaviour
    {
        private const string DevLabel = "DEV";
        private const string RerollOnLabel = "DEV  |  Reroll INF";
        private const string PracticeOffLabel = "DEV  |  F3/F6/F7/F8: practice only";
        private const string HandButtonLabel = "족보 선택";

        // Tab으로 여닫는 치트 키 목록. 기본 GUI 글꼴에 한글이 없을 수 있어 영어로 적는다.
        private const string KeyList =
            "Ctrl+Shift+=   Dev mode on / off\n" +
            "Tab   Show / hide this list\n" +
            "F1   My HP -> full\n" +
            "F2   My HP -> 1\n" +
            "F3   Enemy HP -> full (practice)\n" +
            "F4   Enemy HP -> 1\n" +
            "F5   Win now\n" +
            "F6   Unlimited reroll (practice)\n" +
            "F7   Pick hand rank (practice)\n" +
            "F8   Redraw effect cards (practice)";
        private const string ButtonSkinPath = "컴포넌트/설정_창";
        private const string ButtonSkinLayer = "055_3_stX_btn_배경";

        private static DevCheats _instance;

        // 족보 선택 창의 버튼 순서(0 = 원 페어)와 같은 순서로, 족보마다 손패 7장을 적는다.
        // 앞 5장이 그 족보를 만들고, 뒤 2장은 더 높은 족보가 생기지 않게 고른 카드다.
        private static readonly (Suit suit, Rank rank)[][] HandCards =
        {
            // 원 페어
            new[] { (Suit.Spade, Rank.Ace), (Suit.Heart, Rank.Ace), (Suit.Diamond, Rank.Three), (Suit.Clover, Rank.Six), (Suit.Spade, Rank.Nine), (Suit.Heart, Rank.Jack), (Suit.Diamond, Rank.King) },
            // 투 페어
            new[] { (Suit.Spade, Rank.King), (Suit.Heart, Rank.King), (Suit.Diamond, Rank.Seven), (Suit.Clover, Rank.Seven), (Suit.Spade, Rank.Two), (Suit.Heart, Rank.Five), (Suit.Diamond, Rank.Nine) },
            // 트리플
            new[] { (Suit.Spade, Rank.Queen), (Suit.Heart, Rank.Queen), (Suit.Diamond, Rank.Queen), (Suit.Clover, Rank.Two), (Suit.Spade, Rank.Five), (Suit.Heart, Rank.Eight), (Suit.Diamond, Rank.Jack) },
            // 스트레이트
            new[] { (Suit.Spade, Rank.Five), (Suit.Heart, Rank.Six), (Suit.Diamond, Rank.Seven), (Suit.Clover, Rank.Eight), (Suit.Spade, Rank.Nine), (Suit.Heart, Rank.Queen), (Suit.Diamond, Rank.King) },
            // 플러시
            new[] { (Suit.Heart, Rank.Two), (Suit.Heart, Rank.Five), (Suit.Heart, Rank.Eight), (Suit.Heart, Rank.Jack), (Suit.Heart, Rank.King), (Suit.Spade, Rank.Three), (Suit.Diamond, Rank.Nine) },
            // 풀하우스
            new[] { (Suit.Spade, Rank.Jack), (Suit.Heart, Rank.Jack), (Suit.Diamond, Rank.Jack), (Suit.Spade, Rank.Four), (Suit.Heart, Rank.Four), (Suit.Clover, Rank.Seven), (Suit.Diamond, Rank.Nine) },
            // 포카드
            new[] { (Suit.Spade, Rank.Nine), (Suit.Heart, Rank.Nine), (Suit.Diamond, Rank.Nine), (Suit.Clover, Rank.Nine), (Suit.Spade, Rank.Two), (Suit.Heart, Rank.Six), (Suit.Diamond, Rank.King) },
            // 스트레이트 플러시
            new[] { (Suit.Spade, Rank.Five), (Suit.Spade, Rank.Six), (Suit.Spade, Rank.Seven), (Suit.Spade, Rank.Eight), (Suit.Spade, Rank.Nine), (Suit.Heart, Rank.Two), (Suit.Diamond, Rank.King) },
            // 로열 스트레이트 플러시
            new[] { (Suit.Spade, Rank.Ten), (Suit.Spade, Rank.Jack), (Suit.Spade, Rank.Queen), (Suit.Spade, Rank.King), (Suit.Spade, Rank.Ace), (Suit.Heart, Rank.Two), (Suit.Diamond, Rank.Three) },
        };

        // 표시줄은 화면 오른쪽 아래 구석에서 이만큼 떨어뜨려 오른쪽 정렬로 그린다(왼쪽 위의 메뉴·라운드 글자와 겹치지 않게).
        [SerializeField] private Vector2 _labelMargin = new Vector2(12f, 8f);
        [SerializeField] private Vector2 _labelSize = new Vector2(900f, 40f);
        [SerializeField] private int _labelFontSize = 28;

        // 치트 키 목록은 표시줄 바로 위에 오른쪽 아래 정렬로 그린다.
        [SerializeField] private Vector2 _listSize = new Vector2(500f, 310f);
        [SerializeField] private int _listFontSize = 22;
        [SerializeField] private float _listGap = 4f;
        [SerializeField] private float _listPadding = 10f;

        // 족보 선택 버튼은 전투 화면 위에 따로 만든 캔버스에 놓는다. 좌표는 1920x1080 무대의 왼쪽 위 기준이다.
        // 왼쪽의 족보 점수표와 내 HP 패널 사이 빈자리에 둔다(왼쪽 위 진행 단계 목록을 가리지 않게).
        [SerializeField] private Vector2 _handButtonPosition = new Vector2(20f, 705f);
        [SerializeField] private Vector2 _handButtonSize = new Vector2(220f, 60f);
        [SerializeField] private int _handButtonFontSize = 24;
        [SerializeField] private int _canvasSortingOrder = 500;

        private BattleController _battle;
        private PokerHandView _handView;
        private RectTransform _canvas;
        private GameObject _handButton;
        private Font _font;
        private bool _isOn;
        private bool _unlimitedRerolls;
        private bool _showList;
        private string _label = DevLabel;
        private GUIStyle _labelStyle;
        private GUIStyle _listStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (_instance != null)
            {
                return;
            }

            var go = new GameObject("DevCheats");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<DevCheats>();
        }

        // 연습 화면을 거쳐 들어온 전투이거나, 에디터에서 전투 씬만 바로 실행한 경우(시작 화면 값이 없음)에만 true.
        private static bool IsPracticeAllowed => GameSession.IsPractice || (Application.isEditor && !GameSession.HasDifficulty);

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        // 전투 씬에만 BattleController가 있다. Update에서 찾지 않도록 씬이 바뀔 때 한 번만 찾아 둔다.
        // 족보 선택 버튼의 캔버스는 그 전투 씬에 만들어서, 씬을 떠나면 열린 창과 함께 사라지게 한다.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _battle = FindAnyObjectByType<BattleController>();
            _handView = FindAnyObjectByType<PokerHandView>();
            _canvas = null;
            _handButton = null;

            if (_battle != null && _handView != null)
            {
                var sceneText = FindAnyObjectByType<Text>();
                _font = sceneText != null ? sceneText.font : null;
                BuildCanvas(scene);
            }

            RefreshCheats();
        }

        private void BuildCanvas(Scene scene)
        {
            _canvas = UiBuild.CreateCanvas(null, "DevCheatsCanvas");
            _canvas.GetComponent<Canvas>().sortingOrder = _canvasSortingOrder;
            SceneManager.MoveGameObjectToScene(_canvas.gameObject, scene);

            var image = UiBuild.AddButton("HandPickButton", _canvas, _font, Color.white, HandButtonLabel, _handButtonFontSize, OpenHandPicker);
            var sprite = RuneUiKit.LoadBoxSprite(ButtonSkinPath, ButtonSkinLayer);
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            }

            UiBuild.Place(image.rectTransform, _handButtonPosition.x, _handButtonPosition.y, _handButtonSize.x, _handButtonSize.y);
            _handButton = image.gameObject;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.ctrlKey.isPressed && keyboard.shiftKey.isPressed && keyboard.equalsKey.wasPressedThisFrame)
            {
                _isOn = !_isOn;
                RefreshCheats();
            }

            // 목록은 개발자 모드일 때 어느 화면에서나 Tab으로 여닫는다.
            if (_isOn && keyboard.tabKey.wasPressedThisFrame)
            {
                _showList = !_showList;
            }

            if (!_isOn || _battle == null || _battle.State == null || _battle.State.IsOver)
            {
                return;
            }

            var state = _battle.State;
            if (keyboard.f1Key.wasPressedThisFrame)
            {
                state.Player.Heal(state.Player.MaxHp);
            }
            else if (keyboard.f2Key.wasPressedThisFrame)
            {
                state.Player.LoseHp(state.Player.Hp - 1);
            }
            else if (keyboard.f3Key.wasPressedThisFrame && IsPracticeAllowed)
            {
                state.Enemy.Heal(state.Enemy.MaxHp);
            }
            else if (keyboard.f4Key.wasPressedThisFrame)
            {
                state.Enemy.LoseHp(state.Enemy.Hp - 1);
            }
            else if (keyboard.f5Key.wasPressedThisFrame)
            {
                _battle.DevWin();
            }
            else if (keyboard.f6Key.wasPressedThisFrame && IsPracticeAllowed)
            {
                _unlimitedRerolls = !_unlimitedRerolls;
                RefreshCheats();
            }
            else if (keyboard.f7Key.wasPressedThisFrame && IsPracticeAllowed)
            {
                OpenHandPicker();
            }
            else if (keyboard.f8Key.wasPressedThisFrame && IsPracticeAllowed)
            {
                RedrawEffectCards();
            }
        }

        // 효과 카드 드래프트를 무작위 제안으로 다시 연다. 패를 제출했거나 리롤 중이거나 이미 드래프트 중이면 하지 않는다.
        private void RedrawEffectCards()
        {
            var coordinator = _battle.Coordinator;
            if (coordinator == null || _handView == null || _handView.IsSubmitted || _handView.IsRerollMode
                || coordinator.Player.Draft.IsOpen || !coordinator.DevReopenDraft())
            {
                GameAudio.Play(SoundId.UiError);
            }
        }

        // 개발자 모드·연습 여부가 바뀌면 리롤 무제한, 족보 선택 버튼, 표시줄을 한꺼번에 맞춘다.
        private void RefreshCheats()
        {
            bool practiceCheats = _isOn && IsPracticeAllowed;

            if (_handView != null)
            {
                _handView.DevUnlimitedRerolls = practiceCheats && _unlimitedRerolls;
            }

            if (_handButton != null)
            {
                _handButton.SetActive(practiceCheats);
            }

            if (!IsPracticeAllowed)
            {
                _label = PracticeOffLabel;
            }
            else
            {
                _label = _unlimitedRerolls ? RerollOnLabel : DevLabel;
            }
        }

        // 패를 바꿀 수 있을 때만 족보 선택 창을 연다. 바꿀 수 없으면 오류음만 낸다.
        private void OpenHandPicker()
        {
            if (_canvas == null || UiHandPickWindow.IsOpen)
            {
                return;
            }

            if (!CanChangeHand())
            {
                GameAudio.Play(SoundId.UiError);
                return;
            }

            UiHandPickWindow.Show(_canvas, _font, SetHand);
        }

        // 제출했거나, 리롤 중이거나, 효과 카드를 고르는 중이거나, 승패가 났으면 패를 바꾸지 않는다.
        private bool CanChangeHand()
        {
            if (!_isOn || !IsPracticeAllowed || _battle == null || _handView == null)
            {
                return false;
            }

            if (_battle.State == null || _battle.State.IsOver || _handView.IsSubmitted || _handView.IsRerollMode)
            {
                return false;
            }

            var coordinator = _battle.Coordinator;
            return coordinator == null || !coordinator.Player.Draft.IsOpen;
        }

        // 족보 선택 창에서 확정한 족보(0 = 원 페어)대로 손패 7장을 바꾼다. 창이 떠 있는 동안 상황이 바뀌었으면 다시 확인한다.
        private void SetHand(int handIndex)
        {
            if (!CanChangeHand() || handIndex < 0 || handIndex >= HandCards.Length)
            {
                GameAudio.Play(SoundId.UiError);
                return;
            }

            var cards = HandCards[handIndex];
            var hand = new PokerCardData[cards.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                hand[i] = FindCard(cards[i].suit, cards[i].rank);
                if (hand[i] == null)
                {
                    Debug.LogWarning("개발자 치트: 카드 목록에 필요한 카드가 없어 족보를 바꾸지 못했다.", this);
                    return;
                }
            }

            _handView.SetHand(hand);
        }

        private PokerCardData FindCard(Suit suit, Rank rank)
        {
            foreach (var card in _handView.Database.Cards)
            {
                if (card.Suit == suit && card.Rank == rank)
                {
                    return card;
                }
            }

            return null;
        }

        // 개발자 모드가 켜져 있는지 화면 오른쪽 아래에 표시한다.
        private void OnGUI()
        {
            if (!_isOn)
            {
                return;
            }

            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = _labelFontSize,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.LowerRight
                };
                _labelStyle.normal.textColor = Color.red;
            }

            var position = new Vector2(Screen.width - _labelSize.x - _labelMargin.x, Screen.height - _labelSize.y - _labelMargin.y);
            GUI.Label(new Rect(position, _labelSize), _label, _labelStyle);

            if (!_showList)
            {
                return;
            }

            if (_listStyle == null)
            {
                _listStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = _listFontSize,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset((int)_listPadding, (int)_listPadding, (int)_listPadding, (int)_listPadding)
                };
                _listStyle.normal.textColor = Color.white;
            }

            // DEV 글자 바로 위, 오른쪽 끝을 맞춰 반투명 상자 안에 목록을 그린다.
            var listPosition = new Vector2(Screen.width - _listSize.x - _labelMargin.x, position.y - _listSize.y - _listGap);
            GUI.Box(new Rect(listPosition, _listSize), KeyList, _listStyle);
        }
    }
}
