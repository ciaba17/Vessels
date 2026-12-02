using System;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization.Components;
using Vessels.Networking;
using Vessels.UI;
using static Vessels.Editor.PrototypeAssetUtility;

namespace Vessels.Editor
{
    /// <summary>Builds the connect menu (uGUI, legacy text) and the scene's event system.</summary>
    internal static class ConnectMenuBuilder
    {
        public const string CanvasName = "ConnectMenu";
        public const string EventSystemName = "EventSystem";

        private const string BuiltinFont = "LegacyRuntime.ttf";
        private const string UiSprite = "UI/Skin/UISprite.psd";
        private const string InputFieldSprite = "UI/Skin/InputFieldBackground.psd";

        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        private static readonly Vector2 PanelSize = new Vector2(560f, 540f);
        private static readonly Color PanelColor = new Color(0.05f, 0.08f, 0.12f, 0.85f);
        private static readonly Color TextColor = new Color(0.92f, 0.95f, 1f);
        private static readonly Color FieldTextColor = new Color(0.1f, 0.1f, 0.12f);
        private static readonly RectOffset PanelPadding = new RectOffset(40, 40, 36, 36);
        private const float Spacing = 10f;
        private const int TitleSize = 48;
        private const int LabelSize = 22;
        private const int FieldSize = 24;
        private const float RowHeight = 48f;
        private const float StatusHeight = 60f;

        public static void Build(SessionLauncher session)
        {
            var font = Resources.GetBuiltinResource<Font>(BuiltinFont);

            var eventSystem = new GameObject(EventSystemName, typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetAsLastSibling();

            var canvasObject = new GameObject(CanvasName, typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler),
                typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.VerticalLayoutGroup));
            panel.transform.SetParent(canvasObject.transform, worldPositionStays: false);
            ((RectTransform)panel.transform).sizeDelta = PanelSize;
            panel.GetComponent<UnityEngine.UI.Image>().color = PanelColor;
            var layout = panel.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.padding = PanelPadding;
            layout.spacing = Spacing;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            Label(panel.transform, "Title", UiStrings.MenuTitle, TitleSize, font, TextAnchor.MiddleCenter);
            Label(panel.transform, "AddressLabel", UiStrings.MenuAddress, LabelSize, font, TextAnchor.LowerLeft);
            var address = Field(panel.transform, "AddressField", font);
            Label(panel.transform, "PortLabel", UiStrings.MenuPort, LabelSize, font, TextAnchor.LowerLeft);
            var port = Field(panel.transform, "PortField", font);
            port.contentType = UnityEngine.UI.InputField.ContentType.IntegerNumber;
            var host = ButtonWithLabel(panel.transform, "HostButton", UiStrings.MenuHost, font);
            var join = ButtonWithLabel(panel.transform, "JoinButton", UiStrings.MenuJoin, font);
            var status = Label(panel.transform, "Status", UiStrings.StatusConnecting, LabelSize, font,
                TextAnchor.MiddleCenter);
            status.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = StatusHeight;

            var menu = canvasObject.AddComponent<ConnectMenu>();
            SetReference(menu, "session", session);
            SetReference(menu, "panel", panel);
            SetReference(menu, "addressField", address);
            SetReference(menu, "portField", port);
            SetReference(menu, "hostButton", host);
            SetReference(menu, "joinButton", join);
            SetReference(menu, "statusText", status);
            SetStatusMessages(menu);
        }

        private static void SetStatusMessages(ConnectMenu menu)
        {
            var messages = new (SessionStatus status, string key)[]
            {
                (SessionStatus.Connecting, UiStrings.StatusConnecting),
                (SessionStatus.ConnectionFailed, UiStrings.StatusConnectionFailed),
                (SessionStatus.ServerFull, UiStrings.StatusServerFull),
                (SessionStatus.Disconnected, UiStrings.StatusDisconnected),
            };

            var serialized = new SerializedObject(menu);
            var list = serialized.FindProperty("statusMessages");
            list.arraySize = messages.Length;
            for (var i = 0; i < messages.Length; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("status").enumValueIndex = (int)messages[i].status;
                element.FindPropertyRelative("message").boxedValue = UiStrings.Get(messages[i].key);
            }

            serialized.FindProperty("invalidPortMessage").boxedValue = UiStrings.Get(UiStrings.StatusInvalidPort);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static LocalizeStringEvent Label(Transform parent, string name, string key, int size, Font font,
            TextAnchor alignment)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Text),
                typeof(UnityEngine.UI.LayoutElement));
            label.transform.SetParent(parent, worldPositionStays: false);
            var text = label.GetComponent<UnityEngine.UI.Text>();
            StyleText(text, font, size, TextColor, alignment);
            label.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = size * 1.6f;
            return Localize(text, key);
        }

        private static UnityEngine.UI.InputField Field(Transform parent, string name, Font font)
        {
            var field = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.InputField), typeof(UnityEngine.UI.LayoutElement));
            field.transform.SetParent(parent, worldPositionStays: false);
            field.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = RowHeight;
            var image = field.GetComponent<UnityEngine.UI.Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(InputFieldSprite);
            image.type = UnityEngine.UI.Image.Type.Sliced;

            var textObject = new GameObject("Text", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            textObject.transform.SetParent(field.transform, worldPositionStays: false);
            Stretch((RectTransform)textObject.transform, inset: 12f);
            var text = textObject.GetComponent<UnityEngine.UI.Text>();
            StyleText(text, font, FieldSize, FieldTextColor, TextAnchor.MiddleLeft);
            text.supportRichText = false;

            var input = field.GetComponent<UnityEngine.UI.InputField>();
            input.textComponent = text;
            input.targetGraphic = image;
            return input;
        }

        private static UnityEngine.UI.Button ButtonWithLabel(Transform parent, string name, string key, Font font)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.Button), typeof(UnityEngine.UI.LayoutElement));
            buttonObject.transform.SetParent(parent, worldPositionStays: false);
            buttonObject.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = RowHeight;
            var image = buttonObject.GetComponent<UnityEngine.UI.Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(UiSprite);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            var button = buttonObject.GetComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;

            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            labelObject.transform.SetParent(buttonObject.transform, worldPositionStays: false);
            Stretch((RectTransform)labelObject.transform, inset: 0f);
            var text = labelObject.GetComponent<UnityEngine.UI.Text>();
            StyleText(text, font, FieldSize, FieldTextColor, TextAnchor.MiddleCenter);
            Localize(text, key);
            return button;
        }

        private static void StyleText(UnityEngine.UI.Text text, Font font, int size, Color color, TextAnchor alignment)
        {
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
        }

        /// <summary>Binds the text to a string table entry through a LocalizeStringEvent.</summary>
        private static LocalizeStringEvent Localize(UnityEngine.UI.Text text, string key)
        {
            var localize = text.gameObject.AddComponent<LocalizeStringEvent>();
            localize.StringReference = UiStrings.Get(key);
            var setText = (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), text, "set_text");
            UnityEventTools.AddPersistentListener(localize.OnUpdateString, setText);
            var index = localize.OnUpdateString.GetPersistentEventCount() - 1;
            localize.OnUpdateString.SetPersistentListenerState(index, UnityEventCallState.EditorAndRuntime);
            localize.RefreshString();
            return localize;
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, 0f);
            rect.offsetMax = new Vector2(-inset, 0f);
        }
    }
}
