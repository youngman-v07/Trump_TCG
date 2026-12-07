using System;
using System.Collections.Generic;
using Core;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 정산에서 내 족보가 완성되면 화면을 어둡게 하고 캐릭터, 가로지르는 띠, 족보를 보여 주는 컷신.
    // 씬에 오브젝트를 두지 않으려고 감독이 코드로 만들고, 움직임은 감독의 Tick이 돌린다.
    public class UiHandCutIn : MonoBehaviour
    {
        private const string SpriteFolder = "RuneUI/족보컷신/";
        private const int CardCount = 5;

        [Serializable]
        private class BandColor
        {
            [SerializeField] private HandRank _handRank;
            [SerializeField] private Color _color;

            public HandRank HandRank => _handRank;
            public Color Color => _color;

            public BandColor(HandRank handRank, Color color)
            {
                _handRank = handRank;
                _color = color;
            }
        }

        // 각 단계가 시작하고 끝나는 시각(초).
        [Serializable]
        private class Timing
        {
            [SerializeField] private float _total;
            [SerializeField] private Vector2 _character;
            [SerializeField] private Vector2 _band;
            [SerializeField] private Vector2 _name;
            [SerializeField] private float _exitStart;

            public float Total => _total;
            public Vector2 Character => _character;
            public Vector2 Band => _band;
            public Vector2 Name => _name;
            public float ExitStart => _exitStart;

            public Timing(float total, Vector2 character, Vector2 band, Vector2 name, float exitStart)
            {
                _total = total;
                _character = character;
                _band = band;
                _name = name;
                _exitStart = exitStart;
            }
        }

        private sealed class Card
        {
            public RectTransform Rect;
            public Image Shadow;
            public Image Face;
        }

        [Header("시간 (초)")]
        [SerializeField] private Timing _shortTiming = new Timing(1f, new Vector2(0.05f, 0.28f), new Vector2(0.12f, 0.3f), new Vector2(0.3f, 0.46f), 0.8f);
        [SerializeField] private Timing _longTiming = new Timing(2f, new Vector2(0.05f, 0.3f), new Vector2(0.15f, 0.35f), new Vector2(1f, 1.18f), 1.78f);
        [SerializeField] private float _dimSeconds = 0.12f;
        [SerializeField] private float _cardStart = 0.4f;
        [SerializeField] private float _cardStagger = 0.1f;
        [SerializeField] private float _cardSeconds = 0.18f;
        [SerializeField] private Vector2 _scoreTime = new Vector2(1.15f, 1.3f);

        [Header("띠 (1920x1080 가운데 기준)")]
        [SerializeField] private float _tilt = 5.36f;
        [SerializeField] private Color _dimColor = new Color(0.02f, 0.02f, 0.031f, 0.67f);
        [SerializeField] private Vector2 _bandCenter = new Vector2(0f, -25f);
        [SerializeField] private Vector2 _bandSize = new Vector2(2200f, 647f);
        [SerializeField] private float _bandOpacity = 0.96f;
        [SerializeField] private float _edgeHeight = 18f;
        [SerializeField] private float _underHeight = 48f;
        [SerializeField] private Color _edgeColor = new Color(0.906f, 0.667f, 0.243f, 1f);
        [SerializeField] private Color _underColor = new Color(0.063f, 0.039f, 0.055f, 1f);

        [SerializeField]
        private List<BandColor> _bandColors = new List<BandColor>
        {
            new BandColor(HandRank.OnePair, new Color(0.369f, 0.204f, 0.031f, 1f)),
            new BandColor(HandRank.TwoPair, new Color(0.055f, 0.275f, 0.322f, 1f)),
            new BandColor(HandRank.ThreeOfAKind, new Color(0.204f, 0.141f, 0.361f, 1f)),
            new BandColor(HandRank.Straight, new Color(0.063f, 0.204f, 0.408f, 1f)),
            new BandColor(HandRank.Flush, new Color(0.29f, 0.047f, 0.094f, 1f)),
            new BandColor(HandRank.FullHouse, new Color(0.086f, 0.196f, 0.141f, 1f)),
            new BandColor(HandRank.FourOfAKind, new Color(0.055f, 0.086f, 0.22f, 1f)),
            new BandColor(HandRank.StraightFlush, new Color(0.039f, 0.306f, 0.204f, 1f)),
            new BandColor(HandRank.RoyalStraightFlush, new Color(0.51f, 0.102f, 0.071f, 1f))
        };

        [Header("캐릭터")]
        // 키가 큰 그림(지붕, 창끝)도 머리와 발이 화면 안에 들어오는 크기다.
        [SerializeField] private Vector2 _characterPosition = new Vector2(523f, -5f);
        [SerializeField] private Vector2 _characterSize = new Vector2(746f, 1100f);
        [SerializeField] private float _characterEnterOffset = 900f;
        [SerializeField] private float _characterExitOffset = 200f;
        [SerializeField] private Vector2 _characterShadowOffset = new Vector2(30f, -14f);
        [SerializeField] private float _characterShadowOpacity = 0.55f;

        [Header("카드 5장")]
        [SerializeField] private Vector2 _cardSize = new Vector2(180f, 250f);
        [SerializeField] private Vector2 _firstCardPosition = new Vector2(-760f, -5f);
        [SerializeField] private Vector2 _cardStep = new Vector2(196f, 18f);
        [SerializeField] private Vector2 _cardShadowOffset = new Vector2(10f, -12f);
        [SerializeField] private float _cardShadowOpacity = 0.43f;
        [SerializeField] private float _cardStartScale = 1.35f;

        [Header("족보 이름 줄")]
        [SerializeField] private Vector2 _longRowPosition = new Vector2(-770f, -290f);
        [SerializeField] private Vector2 _shortRowPosition = new Vector2(-770f, -95f);
        [SerializeField] private float _rowMaxWidth = 930f;
        [SerializeField] private float _minRowScale = 0.7f;
        [SerializeField] private Vector2 _twoLineRowPosition = new Vector2(-770f, -232f);
        [SerializeField] private float _secondLineDrop = 115f;
        [SerializeField] private float _rowGap = 32f;
        [SerializeField] private float _rowEnterOffset = 120f;
        [SerializeField] private int _nameFontSize = 140;
        [SerializeField] private int _englishFontSize = 48;
        [SerializeField] private int _scoreFontSize = 108;
        [SerializeField] private Color _nameColor = new Color(1f, 0.957f, 0.886f, 1f);
        [SerializeField] private Color _englishColor = new Color(0.906f, 0.667f, 0.243f, 1f);
        [SerializeField] private Color _scoreColor = new Color(1f, 0.82f, 0.251f, 1f);
        [SerializeField] private Color _textOutlineColor = new Color(0.055f, 0.031f, 0.039f, 1f);
        [SerializeField] private float _textOutline = 6f;
        [SerializeField] private float _scoreStartScale = 1.6f;
        [SerializeField] private string _scoreFormat = "{0}점";

        private readonly Card[] _cards = new Card[CardCount];
        private CanvasGroup _group;
        private Image _dim;
        private RectTransform _band;
        private Image _bandImage;
        private Image _character;
        private Image _characterShadow;
        private RectTransform _row;
        private Text _name;
        private Text _english;
        private Text _score;
        private Timing _timing;
        private Vector2 _rowRest;
        private bool _isLong;
        private float _clock;

        public static UiHandCutIn Create(RectTransform parent, Font font)
        {
            var go = new GameObject("HandCutIn", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var cutIn = go.AddComponent<UiHandCutIn>();
            cutIn.Build(font);
            go.SetActive(false);
            return cutIn;
        }

        public bool CanShow(HandRank rank)
        {
            return rank != HandRank.HighCard && LoadSprite(rank) != null;
        }

        public float GetDuration(HandRank rank)
        {
            return IsLong(rank) ? _longTiming.Total : _shortTiming.Total;
        }

        public void Show(HandRank rank, string handName, string englishName, int baseScore, IReadOnlyList<PokerCardData> cards)
        {
            gameObject.SetActive(true);
            _isLong = IsLong(rank);
            _timing = _isLong ? _longTiming : _shortTiming;
            _clock = 0f;

            var sprite = LoadSprite(rank);
            _character.sprite = sprite;
            _characterShadow.sprite = sprite;

            Color bandColor = FindBandColor(rank);
            bandColor.a = _bandOpacity;
            _bandImage.color = bandColor;

            for (int i = 0; i < CardCount; i++)
            {
                Sprite face = _isLong && cards != null && i < cards.Count ? cards[i].Sprite : null;
                _cards[i].Face.sprite = face;
                _cards[i].Shadow.sprite = face;
                _cards[i].Rect.gameObject.SetActive(face != null);
            }

            LayoutRow(handName, englishName, baseScore);
            Apply();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (!gameObject.activeSelf)
            {
                return;
            }

            _clock += dt;
            if (_clock >= _timing.Total)
            {
                Hide();
                return;
            }

            Apply();
        }

        private static bool IsLong(HandRank rank)
        {
            return rank >= HandRank.Straight;
        }

        private static Sprite LoadSprite(HandRank rank)
        {
            return Resources.Load<Sprite>(SpriteFolder + rank);
        }

        private Color FindBandColor(HandRank rank)
        {
            foreach (var entry in _bandColors)
            {
                if (entry.HandRank == rank)
                {
                    return entry.Color;
                }
            }

            return _underColor;
        }

        private void Build(Font font)
        {
            var root = (RectTransform)transform;
            Stretch(root);
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;

            _dim = AddImage("Dim", root, Vector2.zero, Vector2.zero, Color.clear);
            Stretch(_dim.rectTransform);
            BuildBand(root);
            BuildCards(root);

            _characterShadow = AddImage("CharacterShadow", root, Vector2.zero, _characterSize,
                new Color(0f, 0f, 0f, _characterShadowOpacity));
            _characterShadow.preserveAspect = true;
            _character = AddImage("Character", root, Vector2.zero, _characterSize, Color.white);
            _character.preserveAspect = true;

            _row = AddRect("NameRow", root, Vector2.zero, Vector2.zero);
            _row.localRotation = Quaternion.Euler(0f, 0f, _tilt);
            _name = AddText("Name", font, _nameFontSize, _nameColor);
            _english = AddText("English", font, _englishFontSize, _englishColor);
            _score = AddText("Score", font, _scoreFontSize, _scoreColor);
        }

        private void BuildBand(RectTransform root)
        {
            // 띠가 왼쪽 끝에서부터 그어지도록 기준점을 왼쪽 끝에 둔다.
            Vector2 along = Quaternion.Euler(0f, 0f, _tilt) * Vector3.right;
            _bandImage = AddImage("Band", root, _bandCenter - along * (_bandSize.x / 2f), _bandSize, Color.clear);
            _band = _bandImage.rectTransform;
            _band.pivot = new Vector2(0f, 0.5f);
            _band.localRotation = Quaternion.Euler(0f, 0f, _tilt);

            float edgeY = _bandSize.y / 2f - _edgeHeight / 2f;
            AddStripe("TopEdge", edgeY, _edgeHeight, _edgeColor);
            AddStripe("BottomEdge", -edgeY, _edgeHeight, _edgeColor);
            AddStripe("Under", -_bandSize.y / 2f - _underHeight / 2f, _underHeight, _underColor);
        }

        private void AddStripe(string stripeName, float y, float height, Color color)
        {
            var image = AddImage(stripeName, _band, new Vector2(0f, y), new Vector2(0f, height), color);
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
        }

        private void BuildCards(RectTransform root)
        {
            for (int i = 0; i < CardCount; i++)
            {
                var rect = AddRect("Card" + i, root, _firstCardPosition + _cardStep * i, _cardSize);
                rect.localRotation = Quaternion.Euler(0f, 0f, _tilt);
                var card = new Card
                {
                    Rect = rect,
                    Shadow = AddImage("Shadow", rect, _cardShadowOffset, _cardSize, Color.black),
                    Face = AddImage("Face", rect, Vector2.zero, _cardSize, Color.white)
                };
                card.Shadow.preserveAspect = true;
                card.Face.preserveAspect = true;
                _cards[i] = card;
            }
        }

        // 이름 길이가 족보마다 크게 달라서, 이어 붙인 폭이 캐릭터 자리를 넘으면 줄 전체를 줄인다.
        // 너무 많이 줄여야 하면 드문 족보일수록 글자가 작아지므로, 영문과 점수를 둘째 줄로 내린다.
        private void LayoutRow(string handName, string englishName, int baseScore)
        {
            _name.text = handName;
            _english.text = englishName;
            _score.text = string.Format(_scoreFormat, baseScore);
            _score.gameObject.SetActive(_isLong);

            float oneLineWidth = _name.preferredWidth + _rowGap + _english.preferredWidth;
            if (_isLong)
            {
                oneLineWidth += _rowGap + _score.preferredWidth;
            }

            float fit = Mathf.Min(1f, _rowMaxWidth / oneLineWidth);
            bool twoLines = _isLong && fit < _minRowScale;
            float nameScale = twoLines ? Mathf.Min(1f, _rowMaxWidth / _name.preferredWidth) : 1f;
            float secondY = twoLines ? -_secondLineDrop : 0f;

            float x = Place(_name, 0f, 0f, nameScale);
            x = Place(_english, twoLines ? 0f : x + _rowGap, secondY, 1f);
            if (_isLong)
            {
                Place(_score, x + _rowGap, secondY, 1f);
            }

            _row.localScale = Vector3.one * (twoLines ? 1f : fit);
            _rowRest = twoLines ? _twoLineRowPosition : _isLong ? _longRowPosition : _shortRowPosition;
        }

        private static float Place(Text text, float x, float y, float scale)
        {
            float width = text.preferredWidth;
            text.rectTransform.sizeDelta = new Vector2(width, text.fontSize);
            // 점수가 커졌다 돌아올 때 제자리에서 커지도록 기준점은 글자 가운데에 둔다.
            text.rectTransform.anchoredPosition = new Vector2(x + width * scale / 2f, y);
            text.rectTransform.localScale = Vector3.one * scale;
            return x + width * scale;
        }

        private void Apply()
        {
            float exit = Progress(_timing.ExitStart, _timing.Total);
            _group.alpha = 1f - exit;

            Color dim = _dimColor;
            dim.a *= Progress(0f, _dimSeconds);
            _dim.color = dim;

            float enter = EaseOut(Progress(_timing.Character.x, _timing.Character.y));
            Vector2 character = _characterPosition + Vector2.right * (_characterEnterOffset * (1f - enter) + _characterExitOffset * exit);
            _character.rectTransform.anchoredPosition = character;
            _characterShadow.rectTransform.anchoredPosition = character + _characterShadowOffset;

            _band.localScale = new Vector3(EaseOut(Progress(_timing.Band.x, _timing.Band.y)), 1f, 1f);

            for (int i = 0; i < CardCount; i++)
            {
                float start = _cardStart + i * _cardStagger;
                float k = Progress(start, start + _cardSeconds);
                _cards[i].Rect.localScale = Vector3.one * Mathf.Lerp(_cardStartScale, 1f, EaseOut(k));
                _cards[i].Face.color = new Color(1f, 1f, 1f, k);
                _cards[i].Shadow.color = new Color(0f, 0f, 0f, _cardShadowOpacity * k);
            }

            float name = Progress(_timing.Name.x, _timing.Name.y);
            _row.anchoredPosition = _rowRest + Vector2.left * (_rowEnterOffset * (1f - EaseOut(name)));
            SetAlpha(_name, _nameColor, name);
            SetAlpha(_english, _englishColor, name);

            float score = Progress(_scoreTime.x, _scoreTime.y);
            SetAlpha(_score, _scoreColor, score);
            _score.rectTransform.localScale = Vector3.one * Mathf.Lerp(_scoreStartScale, 1f, EaseOut(score));
        }

        private float Progress(float start, float end)
        {
            return Mathf.Clamp01((_clock - start) / Mathf.Max(0.0001f, end - start));
        }

        private static float EaseOut(float t)
        {
            float inverse = 1f - t;
            return 1f - inverse * inverse * inverse;
        }

        private static void SetAlpha(Text text, Color color, float alpha)
        {
            color.a *= alpha;
            text.color = color;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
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

        private Text AddText(string objectName, Font font, int fontSize, Color color)
        {
            var rect = AddRect(objectName, _row, Vector2.zero, Vector2.zero);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = color;
            text.raycastTarget = false;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = _textOutlineColor;
            outline.effectDistance = new Vector2(_textOutline, -_textOutline);
            return text;
        }
    }
}
