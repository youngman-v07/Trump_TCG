using System;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 씬에 놓인 HUD(패널, 이름, HP 막대)에 카지노 테이블 그림을 입히고 자리를 다시 잡는다. 씬 파일은 바꾸지 않는다.
    [Serializable]
    public class BattleHudSkin
    {
        [SerializeField] private string _artFolder = "HUD_카지노";
        [SerializeField] private string _panelFile = "패널_틀.png";
        [SerializeField] private string _playerChipFile = "칩_나.png";
        [SerializeField] private string _enemyChipFile = "칩_상대.png";
        [SerializeField] private string _playerEmblemFile = "문양_스페이드.png";
        [SerializeField] private string _enemyEmblemFile = "문양_다이아.png";
        [SerializeField] private string _barFile = "막대_바탕.png";
        [SerializeField] private string _playerFillFile = "막대_초록.png";
        [SerializeField] private string _enemyFillFile = "막대_빨강.png";

        // 아래 배치 값은 모두 1440 기준이고, 패널 그림의 왼쪽 위 모서리에서 잰다.
        [SerializeField] private Vector2 _panelSizeCss = new Vector2(266f, 172f);
        [SerializeField] private Rect _chipRectCss = new Rect(14f, 16f, 112f, 112f);
        [SerializeField] private Rect _emblemRectCss = new Rect(36f, 38f, 68f, 68f);
        [SerializeField] private Rect _tagRectCss = new Rect(130f, 27f, 120f, 18f);
        [SerializeField] private Rect _nameRectCss = new Rect(130f, 48f, 122f, 22f);
        [SerializeField] private Vector2 _readoutCss = new Vector2(130f, 117f);
        [SerializeField] private Rect _barRectCss = new Rect(18.5f, 128.5f, 229f, 23f);
        [SerializeField] private float _barInsetCss = 5.5f;

        [SerializeField] private string _playerTagName = "You";
        [SerializeField] private string _enemyTagName = "Rival";
        [SerializeField] private string _playerNameName = "MyName";
        [SerializeField] private string _enemyNameName = "OppName";
        [SerializeField] private int _tagFontSize = 15;
        [SerializeField] private int _nameFontSize = 22;
        [SerializeField] private Color _tagColor = new Color(0.851f, 0.643f, 0.255f, 1f);
        [SerializeField] private Color _nameColor = new Color(1f, 0.945f, 0.816f, 1f);

        // 프로토타입 CSS의 box-shadow 5px 5px rgba(0,0,0,.3)를 무대 배율로 늘려 쓴다.
        [SerializeField] private float _shadowCss = 5f;
        [SerializeField] private Color _shadowColor = new Color(0f, 0f, 0f, 0.3f);

        public void Apply(RectTransform hud, RectTransform bar, bool isPlayer)
        {
            var panel = Load(_panelFile);
            var chip = Load(isPlayer ? _playerChipFile : _enemyChipFile);
            var emblem = Load(isPlayer ? _playerEmblemFile : _enemyEmblemFile);
            var barSprite = Load(_barFile);
            var fillSprite = Load(isPlayer ? _playerFillFile : _enemyFillFile);
            var image = hud.GetComponent<Image>();
            var barImage = bar.GetComponent<Image>();
            var fill = bar.Find("Fill") as RectTransform;
            if (panel == null || chip == null || emblem == null || barSprite == null || fillSprite == null
                || image == null || barImage == null || fill == null)
            {
                return;
            }

            SkinPanel(hud, image, panel);
            AddImage(hud, "Chip", chip, _chipRectCss);
            AddImage(hud, "Emblem", emblem, _emblemRectCss);
            SkinText(hud, isPlayer ? _playerTagName : _enemyTagName, _tagRectCss, _tagFontSize, _tagColor);
            SkinText(hud, isPlayer ? _playerNameName : _enemyNameName, _nameRectCss, _nameFontSize, _nameColor);
            SkinBar(bar, barImage, fill, barSprite, fillSprite);
            MoveReadout(bar);
        }

        private Sprite Load(string file)
        {
            return RuneUiKit.LoadLayerFile(_artFolder, file);
        }

        private void SkinPanel(RectTransform hud, Image image, Sprite sprite)
        {
            hud.sizeDelta = _panelSizeCss * RuneUiKit.Scale;
            SetSprite(image, sprite);

            // 피격 반응이 이 Image의 색을 깜빡이므로 그림자는 같은 Image에 붙여 함께 움직이게 한다.
            var shadow = hud.gameObject.AddComponent<Shadow>();
            float distance = _shadowCss * RuneUiKit.Scale;
            shadow.effectDistance = new Vector2(distance, -distance);
            shadow.effectColor = _shadowColor;
        }

        private void SkinText(RectTransform hud, string childName, Rect rectCss, int fontSize, Color color)
        {
            var child = hud.Find(childName) as RectTransform;
            var text = child != null ? child.GetComponent<Text>() : null;
            if (text == null)
            {
                return;
            }

            Place(child, rectCss);
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
        }

        // HpBarView는 Fill의 앵커 끝을 줄여 길이를 바꾼다. 칸 무늬가 찌그러지지 않도록 무늬는 막대 전체 폭으로 두고 Fill이 잘라 보이게 한다.
        private void SkinBar(RectTransform bar, Image image, RectTransform fill, Sprite barSprite, Sprite fillSprite)
        {
            Place(bar, _barRectCss);
            SetSprite(image, barSprite);

            float inset = _barInsetCss * RuneUiKit.Scale;
            fill.offsetMin = new Vector2(inset, inset);
            fill.offsetMax = new Vector2(-inset, -inset);
            var fillImage = fill.GetComponent<Image>();
            if (fillImage != null)
            {
                fillImage.color = Color.clear;
            }

            fill.gameObject.AddComponent<RectMask2D>();
            var go = new GameObject("Segments", typeof(RectTransform));
            go.layer = fill.gameObject.layer;
            go.transform.SetParent(fill, false);
            var segments = (RectTransform)go.transform;
            segments.anchorMin = new Vector2(0f, 0f);
            segments.anchorMax = new Vector2(0f, 1f);
            segments.pivot = new Vector2(0f, 0.5f);
            segments.anchoredPosition = Vector2.zero;
            segments.sizeDelta = new Vector2(_barRectCss.width * RuneUiKit.Scale - inset * 2f, 0f);
            var segmentImage = go.AddComponent<Image>();
            segmentImage.sprite = fillSprite;
            segmentImage.raycastTarget = false;
        }

        // HP 숫자는 막대 위에 붙어 있으므로, 칩 오른쪽 자리를 막대의 왼쪽 위 모서리 기준으로 바꿔 알려 준다.
        private void MoveReadout(RectTransform bar)
        {
            var view = bar.GetComponent<HpBarView>();
            if (view != null)
            {
                var offset = new Vector2(_readoutCss.x - _barRectCss.x, _barRectCss.y - _readoutCss.y);
                view.SetReadoutOrigin(offset * RuneUiKit.Scale);
            }
        }

        private static void AddImage(RectTransform parent, string name, Sprite sprite, Rect rectCss)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, rectCss);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
        }

        private static void Place(RectTransform rect, Rect rectCss)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(rectCss.x, -rectCss.y) * RuneUiKit.Scale;
            rect.sizeDelta = rectCss.size * RuneUiKit.Scale;
        }

        private static void SetSprite(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.color = Color.white;
        }
    }
}
