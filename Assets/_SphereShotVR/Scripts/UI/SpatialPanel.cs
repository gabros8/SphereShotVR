using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace SphereShotVR
{
    internal enum SpatialPanelLayout { Menu, Planning, Aim, Motion, Pause, Settings, Result, Decision }

    [RequireComponent(typeof(Canvas))]
    public sealed class SpatialPanel : MonoBehaviour
    {
        public const string ResourcePath = "SphereShotUI/Panel";
        private const float MetersPerUnit = 0.001f;
        private static readonly float[] ClearViewSlopes = { 0f, 0.18f, 0.35f, 0.55f, 0.8f };
        private static readonly float[] AlternateHeadings = { 0f, -35f, 35f, -70f, 70f };

        [SerializeField] private Image background = null;
        [SerializeField] private TextMeshProUGUI title = null;
        [SerializeField] private TextMeshProUGUI details = null;
        [SerializeField] private Button[] buttons = Array.Empty<Button>();
        [SerializeField, Min(0.6f)] private float preferredDistance = 1.5f;
        [SerializeField, Min(0.6f)] private float fallbackDistance = 1.2f;

        private Canvas canvas;
        private Pose? fixedPlacement;
        private TextMeshProUGUI[] labels;
        private Image[] icons;
        private Image meter;
        private Image meterFill;
        private Image divider;
        private Color panelColor;
        private Color textColor;
        private Color actionColor;
        private Color meterColor;
        private float powerPulseUntil;
        private FeelPlayer powerFeel;
        private FeelPlayer resultFeel;
        private Coroutine resultPulse;
        private const float ResultPulseDuration = 0.48f;
        private const float ResultPulsePeak = 1.12f;
        private const float PowerPulseDuration = 0.20f;

        internal static SpatialPanel Mount(Camera camera, string themeName)
        {
            GameFeedbackAdapter.Install();
            var prefab = Resources.Load<SpatialPanel>(ResourcePath);
            var panel = prefab != null ? Instantiate(prefab) : CreateTemplate();
            panel.gameObject.SetActive(false);
            panel.canvas = panel.GetComponent<Canvas>();
            panel.canvas.worldCamera = camera;
            panel.PrepareStyle(themeName);
            return panel;
        }

        public static SpatialPanel CreateTemplate()
        {
            var root = new GameObject("Panel espacial", typeof(RectTransform), typeof(Canvas),
                typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
            var rect = (RectTransform)root.transform;
            rect.localScale = Vector3.one * MetersPerUnit;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var panel = root.AddComponent<SpatialPanel>();
            panel.background = root.AddComponent<Image>();
            var layout = root.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 18, 18);
            layout.spacing = 10;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            panel.title = CreateText(root.transform, "Título", 35, FontStyles.Bold);
            panel.details = CreateText(root.transform, "Datos", 27, FontStyles.Normal);
            panel.buttons = new Button[5];
            for (int i = 0; i < panel.buttons.Length; i++)
            {
                var option = new GameObject($"Botón {i + 1}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                option.transform.SetParent(root.transform, false);
                option.GetComponent<LayoutElement>().preferredHeight = 54f;
                var button = option.GetComponent<Button>();
                button.targetGraphic = option.GetComponent<Image>();
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                var label = CreateText(option.transform, "Etiqueta", 27, FontStyles.Normal);
                label.alignment = TextAlignmentOptions.Center;
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(8, 0);
                label.rectTransform.offsetMax = new Vector2(-8, 0);
                panel.buttons[i] = button;
            }

            return panel;
        }

        internal void Show(string heading, string description, SpatialPanelLayout layout,
            params (string Label, Action Click, string Icon)[] choices)
        {
            title.text = heading;
            title.gameObject.SetActive(!string.IsNullOrEmpty(heading));
            SetDetails(description);
            title.fontSize = layout == SpatialPanelLayout.Menu ? 64f : layout == SpatialPanelLayout.Aim ? 38f : 46f;
            details.fontSize = layout is SpatialPanelLayout.Result or SpatialPanelLayout.Decision ? 36f : 30f;
            details.fontStyle = layout == SpatialPanelLayout.Planning ? FontStyles.Bold : FontStyles.Normal;
            background.color = layout == SpatialPanelLayout.Menu ? SpatialUiArt.Deep : panelColor;
            powerPulseUntil = 0f;
            powerFeel?.Stop();
            resultFeel?.Stop();
            if (resultPulse != null)
            {
                StopCoroutine(resultPulse);
                resultPulse = null;
            }
            meter.rectTransform.localScale = Vector3.one;
            title.rectTransform.localScale = Vector3.one;
            UpdatePowerPulse();
            meter.gameObject.SetActive(layout == SpatialPanelLayout.Aim);

            for (int i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i];
                button.onClick.RemoveAllListeners();
                button.gameObject.SetActive(i < choices.Length);
                if (i >= choices.Length)
                    continue;

                var choice = choices[i];
                SetButtonLabel(i, choice.Label);
                button.onClick.AddListener(() =>
                {
                    GameFeedbackAdapter.ConfirmUiClick();
                    choice.Click();
                });
                bool card = layout == SpatialPanelLayout.Menu && i < 2;
                bool primary = card || (i == 0 && layout != SpatialPanelLayout.Aim && layout != SpatialPanelLayout.Motion);
                StyleButton(i, choice.Icon, card, primary);
            }

            Arrange(layout, choices.Length);
            gameObject.SetActive(true);
            Place(layout == SpatialPanelLayout.Planning || layout == SpatialPanelLayout.Aim || layout == SpatialPanelLayout.Motion);
        }

        internal void SetDetails(string description)
        {
            if (details.text != description)
                details.text = description;

            details.gameObject.SetActive(!string.IsNullOrEmpty(description));
        }

        internal void SetPower(float value)
        {
            float width = meter.rectTransform.rect.width * Mathf.Clamp01(value);
            meterFill.gameObject.SetActive(width > 0f);
            if (Mathf.Approximately(meterFill.rectTransform.sizeDelta.x, width))
                return;
            SpatialUiArt.Rect(meterFill.rectTransform, 0f, 0f, width, 16f);
        }

        internal void PulsePower(float value)
        {
            foreach (Button button in buttons)
                button.gameObject.SetActive(false);

            SetPower(value);
            powerPulseUntil = Time.unscaledTime + PowerPulseDuration;
            powerFeel ??= FeelPlayer.ForScale(meter.rectTransform, PowerPulseDuration, 1.16f, verticalOnly: true);
            powerFeel?.Play();
            UpdatePowerPulse();
        }

        internal bool UpdatePowerPulse()
        {
            float amount = Mathf.Clamp01((powerPulseUntil - Time.unscaledTime) / PowerPulseDuration);
            meterFill.color = Color.Lerp(meterColor, Color.white, 0.25f * amount);
            if (powerFeel == null)
                meter.rectTransform.localScale = new Vector3(1f, 1f + 0.16f * amount, 1f);
            return amount > 0f;
        }

        internal void PulseResult()
        {
            resultFeel ??= FeelPlayer.ForScale(title.rectTransform, ResultPulseDuration, ResultPulsePeak);
            if (resultFeel != null)
                resultFeel.Play();
            else
                resultPulse = StartCoroutine(PulseResultWithUnity());
        }

        private IEnumerator PulseResultWithUnity()
        {
            float startTime = Time.unscaledTime;
            float progress;
            while ((progress = (Time.unscaledTime - startTime) / ResultPulseDuration) < 1f)
            {
                float pulse = Mathf.Sin(progress * Mathf.PI);
                title.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, ResultPulsePeak, pulse);
                yield return null;
            }

            title.rectTransform.localScale = Vector3.one;
            resultPulse = null;
        }

        internal void SetButtonLabel(int index, string label) => labels[index].text = label;

        private RectTransform LocalRect => (RectTransform)transform;

        private void Arrange(SpatialPanelLayout layout, int count)
        {
            float width = 980f;
            float height = 640f;
            switch (layout)
            {
                case SpatialPanelLayout.Menu:
                    width = 1100f;
                    height = 700f;
                    ArrangeActions(2, 224, 300, width, 56);
                    ArrangeActions(count - 2, 564, 90, width, 56, 2);
                    break;
                case SpatialPanelLayout.Planning:
                    width = 650f;
                    height = 316f;
                    ArrangeActions(count, 196, 90, width, 28);
                    break;
                case SpatialPanelLayout.Aim:
                    width = 530f;
                    height = 426f;
                    SpatialUiArt.Rect(meter.rectTransform, 30, 284, width - 60, 16);
                    ArrangeActions(count, 311, 90, width, 30);
                    break;
                case SpatialPanelLayout.Motion:
                    width = 320f;
                    height = 118f;
                    ArrangeActions(count, 14, 90, width, 12);
                    break;
                case SpatialPanelLayout.Settings:
                    ArrangeActions(1, 218, 90, width, 50);
                    ArrangeActions(2, 320, 90, width, 50, 1);
                    ArrangeActions(1, 422, 90, width, 50, 3);
                    break;
                case SpatialPanelLayout.Decision:
                    ArrangeActions(2, 430, 90, width, 50);
                    ArrangeActions(2, 528, 90, width, 50, 2);
                    break;
                case SpatialPanelLayout.Result:
                    ArrangeActions(count, 505, 90, width, 50);
                    break;
                default:
                    for (int i = 0; i < count; i++)
                        ArrangeActions(1, 218 + i * 101, 90, width, 50, i);
                    break;
            }

            LocalRect.sizeDelta = new Vector2(width, height);
            bool compact = width < 700f;
            float inset = compact ? 28f : 56f;
            float titleHeight = layout == SpatialPanelLayout.Menu ? 92f : 63f;
            float top = compact ? 24f : 42f;
            float bodyHeight = layout == SpatialPanelLayout.Aim ? 185f : layout is SpatialPanelLayout.Result or SpatialPanelLayout.Decision ? 300f : 98f;
            SpatialUiArt.Rect(title.rectTransform, inset, top, width - inset * 2f, titleHeight);
            SpatialUiArt.Rect(details.rectTransform, inset, top + titleHeight + 8, width - inset * 2f, bodyHeight);
            divider.gameObject.SetActive(layout != SpatialPanelLayout.Motion);
            SpatialUiArt.Rect(divider.rectTransform, inset, top + titleHeight - 1, width - inset * 2f, 2f);
        }

        private void ArrangeActions(int count, float y, float height, float width, float inset, int first = 0)
        {
            const float gap = 16f;
            float buttonWidth = (width - inset * 2f - gap * (count - 1)) / count;
            for (int i = 0; i < count; i++)
            {
                int index = first + i;
                SpatialUiArt.Rect((RectTransform)buttons[index].transform, inset + i * (buttonWidth + gap), y, buttonWidth, height);
                bool card = height >= 200f;
                SpatialUiArt.Rect(icons[index].rectTransform, card ? 36f : 18f, card ? 39f : 28f, card ? 84f : 34f, card ? 84f : 34f);
                SpatialUiArt.Rect(labels[index].rectTransform, card ? 36f : 61f, card ? 165f : 9f,
                    buttonWidth - (card ? 72f : 76f), card ? 88f : 72f);
            }
        }

        private void StyleButton(int index, string icon, bool card, bool primary)
        {
            var button = buttons[index];
            var label = labels[index];
            Color action = card ? index == 0 ? SpatialUiArt.Gold : SpatialUiArt.Mint : actionColor;
            Color fill = primary ? action : SpatialUiArt.Raised;
            Color ink = primary ? SpatialUiArt.Deep : textColor;
            label.fontSize = card ? 52f : 34f;
            label.fontStyle = card || primary ? FontStyles.Bold : FontStyles.Normal;
            label.color = ink;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            icons[index].color = ink;
            icons[index].sprite = SpatialUiArt.Glyph(icon);

            var colors = button.colors;
            colors.normalColor = fill;
            colors.highlightedColor = Color.Lerp(fill, Color.white, 0.16f);
            colors.pressedColor = Color.Lerp(fill, Color.black, 0.15f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = Color.Lerp(fill, SpatialUiArt.Stroke, 0.45f);
            colors.fadeDuration = 0.14f;
            button.colors = colors;
        }

        internal void SetFixedPlacement(Transform anchor, float height)
        {
            Vector3 forward = Vector3.ProjectOnPlane(anchor.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;

            forward.Normalize();
            Vector3 center = anchor.position + Vector3.up * height + forward * preferredDistance;
            fixedPlacement = new Pose(center, Quaternion.LookRotation(forward, Vector3.up));
        }

        internal void RecenterCompact() => Place(compact: true);

        private void Place(bool compact)
        {
            if (fixedPlacement.HasValue)
            {
                Pose pose = fixedPlacement.Value;
                transform.SetPositionAndRotation(pose.position, pose.rotation);
                return;
            }

            Transform head = canvas.worldCamera.transform;
            Vector3 horizontal = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (horizontal.sqrMagnitude < 0.0001f)
                horizontal = Vector3.Cross(head.right, Vector3.up);
            horizontal.Normalize();

            if (TryPlace(head.position, head.forward, head.up, preferredDistance, compact))
                return;

            foreach (float rise in ClearViewSlopes)
            {
                Vector3 raised = (horizontal + Vector3.up * rise).normalized;
                if (TryPlace(head.position, raised, Vector3.up, preferredDistance, compact))
                    return;
            }

            // Try a closer lateral placement if a rail or nearby obstacle blocks the preferred heading.
            foreach (float yaw in AlternateHeadings)
            {
                Vector3 side = Quaternion.AngleAxis(yaw, Vector3.up) * horizontal;
                Vector3 raised = (side + Vector3.up * 0.45f).normalized;
                if (TryPlace(head.position, raised, Vector3.up, fallbackDistance, compact))
                    return;
            }

            var fallback = (horizontal + Vector3.up * 0.6f).normalized;
            transform.SetPositionAndRotation(head.position + fallback * fallbackDistance, Quaternion.LookRotation(fallback, Vector3.up));
        }

        private bool TryPlace(Vector3 eye, Vector3 forward, Vector3 up, float distance, bool compact)
        {
            Quaternion rotation = Quaternion.LookRotation(forward, up);
            Vector3 right = rotation * Vector3.right;
            Vector3 vertical = rotation * Vector3.up;
            Vector3 center = eye + forward * distance;
            if (compact)
                center += right * 0.47f + vertical * 0.24f;

            Vector2 halfSize = LocalRect.rect.size * (transform.lossyScale.x * 0.5f);
            Vector3 halfWidth = right * halfSize.x;
            Vector3 halfHeight = vertical * (halfSize.y + 0.035f);
            if (IsOccluded(eye, center) ||
                IsOccluded(eye, center - halfWidth - halfHeight) ||
                IsOccluded(eye, center + halfWidth - halfHeight) ||
                IsOccluded(eye, center - halfWidth + halfHeight) ||
                IsOccluded(eye, center + halfWidth + halfHeight))
                return false;

            transform.SetPositionAndRotation(center, rotation);
            return true;
        }

        private static bool IsOccluded(Vector3 eye, Vector3 point) =>
            Physics.Linecast(eye, point, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private void PrepareStyle(string themeName)
        {
            var theme = Resources.Load<SpatialUiTheme>($"SphereShotUI/{themeName}");
            panelColor = theme != null ? theme.panel : SpatialUiArt.Surface;
            textColor = theme != null ? theme.text : SpatialUiArt.Ink;
            actionColor = theme != null ? theme.action : themeName == "Billiards" ? SpatialUiArt.Gold :
                themeName == "Golf" ? SpatialUiArt.Mint : SpatialUiArt.Secondary;
            LocalRect.localScale = Vector3.one * MetersPerUnit;
            if (TryGetComponent<VerticalLayoutGroup>(out var oldLayout))
                oldLayout.enabled = false;

            SpatialUiArt.Round(background, true);
            title.color = textColor;
            title.alignment = TextAlignmentOptions.TopLeft;
            details.alignment = TextAlignmentOptions.TopLeft;
            details.color = theme != null ? theme.secondary : SpatialUiArt.Secondary;
            if (theme != null && theme.font != null)
                title.font = details.font = theme.font;
            divider = SpatialUiArt.AddImage(transform, "Divisor");
            divider.color = SpatialUiArt.Stroke;

            meter = SpatialUiArt.AddImage(transform, "Potencia");
            meter.color = SpatialUiArt.Deep;
            meterFill = SpatialUiArt.AddImage(meter.transform, "Carga");
            meterColor = theme != null ? theme.accent : actionColor;
            meterFill.color = meterColor;

            labels = new TextMeshProUGUI[buttons.Length];
            icons = new Image[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i];
                var image = (Image)button.targetGraphic;
                image.color = Color.white;
                SpatialUiArt.Round(image, false);
                labels[i] = button.GetComponentInChildren<TextMeshProUGUI>(true);
                if (theme != null && theme.font != null)
                    labels[i].font = theme.font;
                icons[i] = SpatialUiArt.AddImage(button.transform, "Icono");
                button.gameObject.AddComponent<SpatialButtonMotion>();
            }
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, float size, FontStyles style)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(parent, false);
            label.font = TMP_Settings.defaultFontAsset;
            label.fontSize = size;
            label.fontStyle = style;
            label.raycastTarget = false;
            return label;
        }
    }
}
