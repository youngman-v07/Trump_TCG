using System;
using System.Collections.Generic;
using Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Poker_Card
{
    // 타이틀 화면에서 캐릭터 한 명을 랜덤으로 뽑아 세우고, 클릭하면 말풍선으로 인사시킨다.
    public class UiHomeMascot : MonoBehaviour, IPointerClickHandler
    {
        [Serializable]
        private class Entry
        {
            [SerializeField] private string _englishName;
            [SerializeField] private string _koreanName;
            [SerializeField] private string _line;
            [SerializeField] private string _spritePath;
            [SerializeField] private bool _hasHand;
            [SerializeField] private HandRank _handRank;

            public string EnglishName => _englishName;
            public string KoreanName => _koreanName;
            public string Line => _line;
            public string SpritePath => _spritePath;
            public bool HasHand => _hasHand;
            public HandRank HandRank => _handRank;

            public Entry(string englishName, string koreanName, string line, string spritePath, bool hasHand, HandRank handRank)
            {
                _englishName = englishName;
                _koreanName = koreanName;
                _line = line;
                _spritePath = spritePath;
                _hasHand = hasHand;
                _handRank = handRank;
            }
        }

        [SerializeField]
        private List<Entry> _entries = new List<Entry>
        {
            new Entry("ONE PAIR", "원 페어", "둘이면 충분하지!", "RuneUI/족보컷신/OnePair", true, HandRank.OnePair),
            new Entry("TWO PAIR", "투 페어", "박자 맞춰서 두 쌍!", "RuneUI/족보컷신/TwoPair", true, HandRank.TwoPair),
            new Entry("THREE OF A KIND", "트리플", "세 얼굴 중 어느 게 진짜일까?", "RuneUI/족보컷신/ThreeOfAKind", true, HandRank.ThreeOfAKind),
            new Entry("STRAIGHT", "스트레이트", "한 줄로 곧게 갑니다.", "RuneUI/족보컷신/Straight", true, HandRank.Straight),
            new Entry("FLUSH", "플러시", "같은 향으로 맞춰 주세요.", "RuneUI/족보컷신/Flush", true, HandRank.Flush),
            new Entry("FULL HOUSE", "풀하우스", "어서 오십시오. 방은 가득 찼습니다.", "RuneUI/족보컷신/FullHouse", true, HandRank.FullHouse),
            new Entry("FOUR OF A KIND", "포카드", "넷이 모였다. 물러서라.", "RuneUI/족보컷신/FourOfAKind", true, HandRank.FourOfAKind),
            new Entry("STRAIGHT FLUSH", "스트레이트 플러시", "깃발 아래 줄을 서라!", "RuneUI/족보컷신/StraightFlush", true, HandRank.StraightFlush),
            new Entry("ROYAL FLUSH", "로열 스트레이트 플러시", "왕관은 다섯이면 족하다.", "RuneUI/족보컷신/RoyalStraightFlush", true, HandRank.RoyalStraightFlush),
            new Entry("JOKER", "조커", "어서 와! 한 판 할래?", "RuneUI/메인캐릭터/Joker", false, HandRank.HighCard)
        };

        [SerializeField] private string _headingFormat = "{0} · {1}점";

        [Header("캐릭터")]
        [SerializeField] private Vector2 _characterSize = new Vector2(597f, 880f);
        [SerializeField] private Vector2 _shadowOffset = new Vector2(18f, -12f);
        [SerializeField] private float _shadowOpacity = 0.45f;

        [Header("말풍선")]
        [SerializeField] private Vector2 _bubblePosition = new Vector2(0f, -355f);
        [SerializeField] private float _bubbleHeight = 90f;
        [SerializeField] private float _bubblePadding = 70f;
        [SerializeField] private float _bubbleMinWidth = 300f;
        [SerializeField] private float _tailSize = 36f;
        [SerializeField] private float _tailAngle = 45f;
        [SerializeField] private Color _bubbleColor = new Color(1f, 0.957f, 0.886f, 1f);
        [SerializeField] private int _lineFontSize = 28;
        [SerializeField] private Color _lineColor = new Color(0.078f, 0.055f, 0.063f, 1f);

        [Header("클릭 반응")]
        [SerializeField] private Vector2 _hitSize = new Vector2(420f, 840f);
        [SerializeField] private float _bubbleSeconds = 5f;
        [SerializeField] private float _popSeconds = 0.18f;
        [SerializeField] private float _popStartScale = 0.6f;
        [SerializeField] private float _popOvershoot = 1.70158f;
        [SerializeField] private float _bubbleFadeSeconds = 0.4f;

        private CanvasGroup _bubble;
        private float _bubbleElapsed;

        // 타이틀 화면을 다시 열어도 같은 캐릭터가 연달아 나오지 않도록 씬을 넘겨 기억한다.
        private static int _previousIndex = -1;

        public string Label { get; private set; }
        public string Heading { get; private set; }

        public bool Build(Font font, PokerHandScoreTable scoreTable)
        {
            var candidates = new List<int>();
            for (int i = 0; i < _entries.Count; i++)
            {
                if (Resources.Load<Sprite>(_entries[i].SpritePath) != null)
                {
                    candidates.Add(i);
                }
            }

            if (candidates.Count == 0)
            {
                return false;
            }

            _previousIndex = candidates[Pick(candidates.Count, candidates.IndexOf(_previousIndex))];
            var entry = _entries[_previousIndex];

            Label = entry.EnglishName;
            var score = entry.HasHand && scoreTable != null ? scoreTable.GetEntry(entry.HandRank) : null;
            Heading = score != null ? string.Format(_headingFormat, entry.KoreanName, score.Score) : entry.KoreanName;

            var root = (RectTransform)transform;
            var sprite = Resources.Load<Sprite>(entry.SpritePath);
            AddCharacter("MascotShadow", root, sprite, _shadowOffset, new Color(0f, 0f, 0f, _shadowOpacity));
            AddCharacter("Mascot", root, sprite, Vector2.zero, Color.white);
            AddBubble(root, font, entry.Line);
            AddHitArea(root);
            return true;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            _bubbleElapsed = 0f;
            _bubble.gameObject.SetActive(true);
            ApplyBubble();
        }

        private void Update()
        {
            if (_bubble == null || !_bubble.gameObject.activeSelf)
            {
                return;
            }

            _bubbleElapsed += Time.unscaledDeltaTime;
            if (_bubbleElapsed >= _bubbleSeconds)
            {
                _bubble.gameObject.SetActive(false);
                return;
            }

            ApplyBubble();
        }

        // 목표 크기를 살짝 넘었다가 돌아오며 나타나고, 사라지기 직전에는 서서히 옅어진다.
        private void ApplyBubble()
        {
            float t = Mathf.Clamp01(_bubbleElapsed / _popSeconds) - 1f;
            float eased = 1f + (_popOvershoot + 1f) * t * t * t + _popOvershoot * t * t;
            _bubble.transform.localScale = Vector3.one * Mathf.LerpUnclamped(_popStartScale, 1f, eased);
            _bubble.alpha = Mathf.Clamp01((_bubbleSeconds - _bubbleElapsed) / _bubbleFadeSeconds);
        }

        // 직전 자리를 뺀 나머지에서 고른다.
        private static int Pick(int count, int previous)
        {
            if (previous < 0 || count == 1)
            {
                return UnityEngine.Random.Range(0, count);
            }

            int index = UnityEngine.Random.Range(0, count - 1);
            return index >= previous ? index + 1 : index;
        }

        private void AddCharacter(string objectName, RectTransform parent, Sprite sprite, Vector2 position, Color color)
        {
            var image = AddImage(objectName, parent, position, _characterSize, color);
            image.sprite = sprite;
            image.preserveAspect = true;
        }

        private void AddBubble(RectTransform parent, Font font, string line)
        {
            var bubble = AddImage("Bubble", parent, _bubblePosition, new Vector2(_bubbleMinWidth, _bubbleHeight), _bubbleColor);

            var tail = AddImage("Tail", bubble.rectTransform, new Vector2(0f, _bubbleHeight / 2f), Vector2.one * _tailSize, _bubbleColor);
            tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, _tailAngle);

            var textRect = AddRect("Line", bubble.rectTransform, Vector2.zero, new Vector2(_bubbleMinWidth, _bubbleHeight));
            var text = textRect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = _lineFontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = _lineColor;
            text.raycastTarget = false;
            text.text = line;

            bubble.rectTransform.sizeDelta = new Vector2(Mathf.Max(_bubbleMinWidth, text.preferredWidth + _bubblePadding), _bubbleHeight);

            _bubble = bubble.gameObject.AddComponent<CanvasGroup>();
            _bubble.blocksRaycasts = false;
            bubble.gameObject.SetActive(false);
        }

        // 그림보다 좁은 투명 판정 판을 따로 둔다. 그림 전체를 판정으로 쓰면 옆의 빈 곳까지 넓게 눌린다.
        private void AddHitArea(RectTransform parent)
        {
            AddImage("HitArea", parent, Vector2.zero, _hitSize, Color.clear).raycastTarget = true;
        }

        private static RectTransform AddRect(string objectName, RectTransform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image AddImage(string objectName, RectTransform parent, Vector2 position, Vector2 size, Color color)
        {
            var image = AddRect(objectName, parent, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}
