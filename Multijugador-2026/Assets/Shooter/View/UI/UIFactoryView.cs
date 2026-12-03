using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Shooter.View.UI
{
    public sealed class UIFactoryView
    {
        private const float REFERENCE_WIDTH = 1920f;
        private const float REFERENCE_HEIGHT = 1080f;
        private const float WIDTH_HEIGHT_MATCH = 0.5f;
        private const float INPUT_TEXT_INSET = 10f;
        private const string EVENT_SYSTEM_NAME = "EventSystem";

        private static readonly Color buttonColor = new Color(0.18f, 0.2f, 0.26f, 0.95f);
        private static readonly Color inputColor = new Color(0.08f, 0.09f, 0.12f, 0.95f);
        private static readonly Color placeholderColor = new Color(1f, 1f, 1f, 0.35f);

        public bool IsTyping
        {
            get
            {
                GameObject selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
                return selected != null && selected.GetComponent<TMP_InputField>() != null;
            }
        }

        private void OnInputFieldEnded(TMP_InputField inputField)
        {
            if (inputField.wasCanceled)
                ClearSelection();
        }

        public Canvas CreateCanvas(string name, Transform parent, int sortingOrder)
        {
            GameObject canvasObject = new GameObject(name);
            canvasObject.transform.SetParent(parent, false);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler canvasScaler = canvasObject.AddComponent<CanvasScaler>();
            canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasScaler.referenceResolution = new Vector2(REFERENCE_WIDTH, REFERENCE_HEIGHT);
            canvasScaler.matchWidthOrHeight = WIDTH_HEIGHT_MATCH;
            canvasObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null)
                return;

            GameObject eventSystemObject = new GameObject(EVENT_SYSTEM_NAME);
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<InputSystemUIInputModule>();
        }

        public RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            RectTransform panel = CreateRect(parent, name, anchorMin, anchorMax);
            Image image = panel.gameObject.AddComponent<Image>();
            image.color = color;
            return panel;
        }

        public TextMeshProUGUI CreateText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, float fontSize, TextAlignmentOptions alignment)
        {
            RectTransform rect = CreateRect(parent, name, anchorMin, anchorMax);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.parseCtrlCharacters = false;
            return text;
        }

        public Button CreateButton(Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, float fontSize, UnityAction onClick)
        {
            RectTransform rect = CreatePanel(parent, label, anchorMin, anchorMax, buttonColor);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.AddListener(ClearSelection);
            button.onClick.AddListener(onClick);

            TextMeshProUGUI text = CreateText(rect, "Label", Vector2.zero, Vector2.one, fontSize, TextAlignmentOptions.Center);
            text.text = label;
            return button;
        }

        public TMP_InputField CreateInputField(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, float fontSize, string placeholderText)
        {
            RectTransform rect = CreatePanel(parent, name, anchorMin, anchorMax, inputColor);
            RectTransform viewport = CreateRect(rect, "Viewport", Vector2.zero, Vector2.one);
            viewport.offsetMin = new Vector2(INPUT_TEXT_INSET, 0f);
            viewport.offsetMax = new Vector2(-INPUT_TEXT_INSET, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();

            TextMeshProUGUI placeholder = CreateText(viewport, "Placeholder", Vector2.zero, Vector2.one, fontSize, TextAlignmentOptions.MidlineLeft);
            placeholder.text = placeholderText;
            placeholder.color = placeholderColor;
            placeholder.textWrappingMode = TextWrappingModes.NoWrap;

            TextMeshProUGUI text = CreateText(viewport, "Text", Vector2.zero, Vector2.one, fontSize, TextAlignmentOptions.MidlineLeft);
            text.textWrappingMode = TextWrappingModes.NoWrap;

            TMP_InputField inputField = rect.gameObject.AddComponent<TMP_InputField>();
            inputField.targetGraphic = rect.GetComponent<Image>();
            inputField.textViewport = viewport;
            inputField.textComponent = text;
            inputField.placeholder = placeholder;
            inputField.pointSize = fontSize;
            inputField.onEndEdit.AddListener((string editedText) => OnInputFieldEnded(inputField));
            return inputField;
        }

        public void ClearSelection()
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        public RectTransform CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject rectObject = new GameObject(name, typeof(RectTransform));
            rectObject.transform.SetParent(parent, false);
            RectTransform rect = rectObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}
