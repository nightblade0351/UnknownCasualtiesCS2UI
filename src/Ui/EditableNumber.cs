using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>可点击编辑的数值显示。
    /// 点击数字 → 变成输入框；Enter 或点其他地方提交（InputField.onEndEdit）。
    /// 输入时只写数字也可以：百分号 / x / m / °C 等后缀由调用方的 onValue 回调重新格式化补回，
    /// 例如百分比项输入 50 → 显示 50%。数值超出范围时由回调 clamp 后返回实际显示值。</summary>
    public class EditableNumber : MonoBehaviour
    {
        private Text _label;
        private InputField _input;
        private Text _inputText;
        private Image _hover;
        private Text _placeholder;
        private string _display = "";
        private Func<float, string> _onValue;
        private bool _editing;
        private bool _suppressLive;
        private TextAnchor _align;

        public static EditableNumber Create(Transform parent, string name, Vector2 anchor, Vector2 pivot, float x, float y, float w, float h,
            string display, int fontSize, int color, TextAnchor align, Func<float, string> onValue)
        {
            RectTransform rt = Ui.Node(parent, name);
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            EditableNumber n = rt.gameObject.AddComponent<EditableNumber>();
            n._display = display ?? "";
            n._onValue = onValue;
            n._align = align;

            Image hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f); hit.raycastTarget = true;
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None; btn.targetGraphic = hit;

            n._hover = Ui.Rounded(rt, "Hover", 0x8fb0ca, 0f, 3);
            Ui.Fill(n._hover.rectTransform);
            n._hover.raycastTarget = false;

            n._label = Ui.Txt(rt, "Label", n._display, fontSize, color, align);
            Ui.Fill(n._label.rectTransform, 4f, 0f, 4f, 0f);
            n._label.raycastTarget = false;

            Image ibg = Ui.Rounded(rt, "InputBg", 0x081522, 1f, 3);
            Ui.Fill(ibg.rectTransform);
            ibg.raycastTarget = true;
            InputField f = ibg.gameObject.AddComponent<InputField>();
            f.targetGraphic = ibg;
            f.transition = Selectable.Transition.None;
            f.contentType = InputField.ContentType.Standard;
            f.inputType = InputField.InputType.Standard;
            f.lineType = InputField.LineType.SingleLine;
            f.characterLimit = 14;
            f.caretWidth = 2;
            f.customCaretColor = true;
            f.caretColor = Theme.C(Theme.Accent2, 1f);
            f.selectionColor = new Color(0.35f, 0.6f, 0.85f, .55f);
            // 空输入框时用占位文字显示原数值；开始编辑会清空输入框，避免“光标在开头导致 0 + 50 = 500”的问题。
            Text ph = Ui.Txt(ibg.transform, "Ph", "", fontSize, 0x6d8298, align);
            ph.supportRichText = false;
            Ui.Fill(ph.rectTransform, 4f, 0f, 4f, 0f);
            ph.raycastTarget = false;
            f.placeholder = ph;
            n._placeholder = ph;
            Text it = Ui.Txt(ibg.transform, "Text", "", fontSize, color, align);
            it.supportRichText = false;
            Ui.Fill(it.rectTransform, 4f, 0f, 4f, 0f);
            it.raycastTarget = false;
            f.textComponent = it;
            f.text = "";
            n._input = f; n._inputText = it;
            f.onEndEdit.AddListener(delegate(string s) { n.Commit(s); });
            // 输入过程中即时应用合法数值：即使失焦后页面重建，也不会丢失已输入的值。
            f.onValueChanged.AddListener(delegate(string s) { n.LiveApply(s); });
            ibg.gameObject.SetActive(false);

            HoverFx hf = rt.gameObject.AddComponent<HoverFx>();
            hf.autoTint = true; hf.tint = n._hover; hf.whiteHover = false;
            hf.normal = new Color(1f, 1f, 1f, 0f); hf.hover = new Color(1f, 1f, 1f, .10f); hf.press = new Color(1f, 1f, 1f, .18f);
            hf.speed = 20f;
            hf.onClick = delegate { n.BeginEdit(); };
            return n;
        }

        public void SetDisplay(string s)
        {
            _display = s ?? "";
            if (_label != null && !_editing) _label.text = _display;
        }

        private void BeginEdit()
        {
            if (_editing || _input == null) return;
            _editing = true;
            _label.gameObject.SetActive(false);
            _input.gameObject.SetActive(true);
            _suppressLive = true;
            // 清空输入框（占位显示原数值）：无论光标落在哪，输入的新数字都是完整的新值。
            if (_placeholder != null) _placeholder.text = ExtractNumberText(_display);
            _input.text = "";
            _suppressLive = false;
            _input.ActivateInputField();
            if (_input.textComponent != null) _input.textComponent.alignment = _align;
        }

        private static string ExtractNumberText(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            Match m = Regex.Match(s, @"-?\d+(?:[.,]\d+)?");
            return m.Success ? m.Value : s;
        }

        private void Update()
        {
            if (!_editing) return;
            // Enter 保存：不依赖 InputField 的 submit 事件（某些输入环境/焦点状态下不会触发）。
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                Commit(_input != null ? _input.text : "");
                return;
            }
            // 点其他地方保存：鼠标在编辑框外按下时立即提交，避免目标按钮触发重建导致值丢失。
            if (Input.GetMouseButtonDown(0) && !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, Input.mousePosition, null))
            {
                Commit(_input != null ? _input.text : "");
            }
        }

        private void LiveApply(string s)
        {
            if (!_editing || _suppressLive || _onValue == null) return;
            float v;
            if (!TryParseNumber(s, out v)) return;
            try
            {
                string res = _onValue(v);
                if (!string.IsNullOrEmpty(res)) _display = res;
            }
            catch (Exception e) { Log.Warn("数值编辑应用失败：" + e.Message); }
        }

        private void Commit(string s)
        {
            if (!_editing) return;
            _editing = false;
            float v;
            if (TryParseNumber(s, out v) && _onValue != null)
            {
                string res = null;
                try { res = _onValue(v); }
                catch (Exception e) { Log.Warn("数值编辑应用失败：" + e.Message); }
                if (!string.IsNullOrEmpty(res)) _display = res;
            }
            if (_input != null) _input.gameObject.SetActive(false);
            if (_label != null)
            {
                _label.gameObject.SetActive(true);
                _label.text = _display;
            }
        }

        private static bool TryParseNumber(string s, out float v)
        {
            v = 0f;
            if (string.IsNullOrEmpty(s)) return false;
            Match m = Regex.Match(s, @"-?\d+(?:[.,]\d+)?");
            if (!m.Success) return false;
            string num = m.Value.Replace(',', '.');
            return float.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }
    }
}
