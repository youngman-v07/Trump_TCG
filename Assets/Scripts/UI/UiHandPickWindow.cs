using System;
using Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Poker_Card
{
    // 개발자 치트(DevCheats)의 "족보 선택" 창. 검은 반투명 화면 위에 족보 버튼 9개와 취소·확정 버튼을 띄운다.
    // 족보를 하나 고르고 확정을 누르면 그 순서 번호(0 = 원 페어)를 알려 준다. 창 밖·Esc·취소는 아무것도 하지 않고 닫는다.
    // 모양은 UiConfirmWindow와 같은 스킨·크기 규칙을 쓴다. 열 때마다 새로 만들고 닫으면 지운다.
    public class UiHandPickWindow : MonoBehaviour
    {
        private const string SkinPath = "컴포넌트/확인_창";
        private const string ButtonPath = "컴포넌트/설정_창";
        private const string NormalLayer = "004_3_cfNo_btn_배경";
        private const string SelectedLayer = "055_3_stX_btn_배경";

        // 1440 기준 프로토타입 크기와 글자 크기.
        private const float WidthCss = 640f;
        private const float PaddingCss = 30f;
        private const float TitleFontCss = 24f;
        private const float BodyFontCss = 14f;
        private const float ButtonHeightCss = 47f;
        private const float ButtonFontCss = 17f;
        private const float ButtonPadCss = 20f;
        private const float GapCss = 10f;
        private const int Columns = 3;

        private const string Title = "족보 선택 (개발자)";
        private const string Message = "고른 족보가 나오도록 손패 7장을 바꿉니다.";
        private const string CancelLabel = "취소";
        private const string ConfirmLabel = "확정";

        // DevCheats의 족보 순서와 같아야 한다. 이름은 족보 점수표(PokerHandScoreTable)의 표시 이름과 같게 적었다.
        private static readonly string[] HandNames =
        {
            "원 페어", "투 페어", "트리플", "스트레이트", "플러시",
            "풀하우스", "포카드", "스트레이트 플러시", "로열 스트레이트 플러시"
        };

        // 확인 창(0.6)보다 진하게 덮어서 뒤의 전투 화면이 창에 방해되지 않게 한다.
        private static readonly Color DimColor = new Color(0f, 0f, 0f, 0.82f);
        private static readonly Color TextColor = new Color(0.957f, 0.945f, 0.91f, 1f);
        private static readonly Color MutedColor = new Color(0.624f, 0.796f, 0.722f, 1f);

        private static UiHandPickWindow _open;

        private Action<int> _onConfirm;
        private Image[] _handButtons;
        private Button _confirmButton;
        private Sprite _normalSprite;
        private Sprite _selectedSprite;
        private int _selected = -1;

        public static bool IsOpen => _open != null;

        public static UiHandPickWindow Show(RectTransform parent, Font font, Action<int> onConfirm)
        {
            if (_open != null)
            {
                return _open;
            }

            var go = new GameObject("HandPickWindow", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            _open = go.AddComponent<UiHandPickWindow>();
            _open._onConfirm = onConfirm;
            _open.Build(font);
            GameAudio.Play(SoundId.UiOpen);
            return _open;
        }

        private void OnDestroy()
        {
            if (_open == this)
            {
                _open = null;
            }
        }

        private void Build(Font font)
        {
            float s = RuneUiKit.Scale;
            var root = (RectTransform)transform;
            UiBuild.Stretch(root);
            var dim = gameObject.AddComponent<Image>();
            dim.color = DimColor;
            gameObject.AddComponent<Button>().onClick.AddListener(Close);

            _normalSprite = RuneUiKit.LoadBoxSprite(SkinPath, NormalLayer);
            _selectedSprite = RuneUiKit.LoadBoxSprite(ButtonPath, SelectedLayer);

            float width = WidthCss * s;
            float pad = PaddingCss * s;
            float gap = GapCss * s;
            var box = UiBuild.AddImage("Box", root, new Color(0.06f, 0.23f, 0.18f, 1f));
            SetSkin(box, RuneUiKit.LoadBoxSprite(SkinPath, "mbox_배경"));
            var boxRect = box.rectTransform;
            boxRect.anchorMin = boxRect.anchorMax = boxRect.pivot = new Vector2(0.5f, 0.5f);

            // 창 안을 눌러도 바깥(닫기) 판정으로 넘어가지 않게 상자가 클릭을 받아 삼킨다.
            box.raycastTarget = true;
            box.gameObject.AddComponent<UiClickRelay>();

            float y = pad;
            var titleText = AddText(boxRect, font, Mathf.RoundToInt(TitleFontCss * s), TextColor, FontStyle.Bold);
            titleText.text = Title;
            float titleHeight = TitleFontCss * s * 1.45f;
            UiBuild.Place(titleText.rectTransform, pad, y, width - pad * 2f, titleHeight);
            y += titleHeight + gap;

            var body = AddText(boxRect, font, Mathf.RoundToInt(BodyFontCss * s), MutedColor, FontStyle.Normal);
            body.text = Message;
            float bodyHeight = BodyFontCss * s * 1.6f;
            UiBuild.Place(body.rectTransform, pad, y, width - pad * 2f, bodyHeight);
            y += bodyHeight + gap * 2f;

            // 족보 버튼 9개를 3줄 3칸으로 놓는다.
            float buttonHeight = ButtonHeightCss * s;
            float cellWidth = (width - pad * 2f - gap * (Columns - 1)) / Columns;
            _handButtons = new Image[HandNames.Length];
            for (int i = 0; i < HandNames.Length; i++)
            {
                int index = i;
                var image = AddButton(boxRect, font, HandNames[i], () => Select(index));

                // "로열 스트레이트 플러시"처럼 긴 이름은 칸에 맞게 글자를 줄인다.
                var label = image.GetComponentInChildren<Text>();
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                label.resizeTextForBestFit = true;
                label.resizeTextMaxSize = label.fontSize;
                label.resizeTextMinSize = Mathf.RoundToInt(BodyFontCss * s);
                int row = i / Columns;
                int column = i % Columns;
                UiBuild.Place(image.rectTransform, pad + column * (cellWidth + gap), y + row * (buttonHeight + gap), cellWidth, buttonHeight);
                _handButtons[i] = image;
            }

            int rows = (HandNames.Length + Columns - 1) / Columns;
            y += rows * (buttonHeight + gap) + gap;

            // 아래 오른쪽에 확정(파랑), 그 왼쪽에 취소(회색). 족보를 고르기 전에는 확정을 누를 수 없다.
            var confirm = AddButton(boxRect, font, ConfirmLabel, OnConfirm);
            SetSkin(confirm, _selectedSprite);
            var cancel = AddButton(boxRect, font, CancelLabel, Close);
            float confirmWidth = confirm.GetComponentInChildren<Text>().preferredWidth + ButtonPadCss * 2f * s;
            float cancelWidth = cancel.GetComponentInChildren<Text>().preferredWidth + ButtonPadCss * 2f * s;
            UiBuild.Place(confirm.rectTransform, width - pad - confirmWidth, y, confirmWidth, buttonHeight);
            UiBuild.Place(cancel.rectTransform, width - pad - confirmWidth - gap - cancelWidth, y, cancelWidth, buttonHeight);
            _confirmButton = confirm.GetComponent<Button>();
            _confirmButton.interactable = false;
            y += buttonHeight + pad;

            boxRect.sizeDelta = new Vector2(width, y);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
        }

        // 고른 족보 버튼만 파란 스킨으로 바꿔서 어떤 족보가 골라졌는지 보이게 한다.
        private void Select(int index)
        {
            GameAudio.Play(SoundId.CardRerollMark);
            _selected = index;
            for (int i = 0; i < _handButtons.Length; i++)
            {
                SetSkin(_handButtons[i], i == _selected ? _selectedSprite : _normalSprite);
            }

            _confirmButton.interactable = true;
        }

        private void OnConfirm()
        {
            if (_selected < 0)
            {
                return;
            }

            GameAudio.Play(SoundId.UiConfirm);
            var action = _onConfirm;
            int selected = _selected;
            Close();
            action?.Invoke(selected);
        }

        private void Close()
        {
            Destroy(gameObject);
        }

        private Image AddButton(RectTransform parent, Font font, string label, UnityEngine.Events.UnityAction onClick)
        {
            var image = UiBuild.AddButton("Button", parent, font, Color.white, label, Mathf.RoundToInt(ButtonFontCss * RuneUiKit.Scale), onClick);
            SetSkin(image, _normalSprite);
            UiBuild.SetButtonColors(image.GetComponent<Button>(), Color.white);
            return image;
        }

        private static Text AddText(RectTransform parent, Font font, int size, Color color, FontStyle style)
        {
            var text = UiBuild.AddText("Text", parent, font, size, color, style, TextAnchor.MiddleLeft);
            text.raycastTarget = false;
            return text;
        }

        private static void SetSkin(Image image, Sprite sprite)
        {
            if (sprite == null)
            {
                return;
            }

            image.sprite = sprite;
            image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = Color.white;
        }
    }
}
