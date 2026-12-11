using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Small helpers to build the menus with Unity's UI from code,
// so every screen uses the same colours, font and button style.
public static class UIBuilder
{
    public static readonly Color Background = new Color(0.07f, 0.08f, 0.11f, 1f);
    public static readonly Color PanelColor = new Color(0.06f, 0.07f, 0.10f, 0.92f);
    public static readonly Color Ice = new Color(0.62f, 0.83f, 1f, 1f);
    public static readonly Color Gold = new Color(1f, 0.82f, 0.35f, 1f);
    public static readonly Color TextColor = new Color(0.93f, 0.95f, 1f, 1f);
    public static readonly Color ButtonColor = new Color(0.16f, 0.22f, 0.32f, 1f);

    static Font font;
    public static Font Font
    {
        get
        {
            // Exocet Heavy, from Assets/Resources/Fonts. Falls back to Unity's font if it's missing.
            if (font == null) font = Resources.Load<Font>("Fonts/ExocetHeavy");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    public static Canvas MakeCanvas(string name, int sortOrder)
    {
        GameObject go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        EnsureEventSystem();
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
        GameObject go = new GameObject("EventSystem", typeof(EventSystem));
        InputSystemUIInputModule module = go.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
    }

    // Anchors a rect at a point of its parent (0..1) with a pixel offset and size
    public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image Panel(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        Stretch(image.rectTransform);
        return image;
    }

    public static Text Label(Transform parent, string text, int size, TextAnchor anchor, Color color)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(CapsText));
        go.transform.SetParent(parent, false);
        Text t = go.GetComponent<CapsText>();
        t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        // Exocet is wider than the default font: shrink a bit if a text doesn't fit its box
        t.resizeTextForBestFit = true;
        t.resizeTextMaxSize = size;
        t.resizeTextMinSize = Mathf.Max(10, size / 2);
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.6f);
        outline.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    public static Button MakeButton(Transform parent, string label, UnityAction onClick)
    {
        GameObject go = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = Color.white;

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = ButtonColor;
        colors.highlightedColor = new Color(0.25f, 0.38f, 0.55f, 1f);
        colors.selectedColor = new Color(0.25f, 0.38f, 0.55f, 1f);
        colors.pressedColor = Ice;
        colors.disabledColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
        button.colors = colors;
        button.onClick.AddListener(() => GameAudio.Play(Sfx.Click));
        button.onClick.AddListener(onClick);

        Text text = Label(go.transform, label, 40, TextAnchor.MiddleCenter, TextColor);
        Stretch(text.rectTransform);
        return button;
    }

    // A column of buttons centred at "position", each one size wide/high
    public static Button[] ButtonColumn(Transform parent, Vector2 position, Vector2 size, float gap,
                                        params (string label, UnityAction action)[] buttons)
    {
        Button[] result = new Button[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            Button b = MakeButton(parent, buttons[i].label, buttons[i].action);
            Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f),
                  position + new Vector2(0f, -i * (size.y + gap)), size);
            result[i] = b;
        }
        return result;
    }

    // True while the player is typing in a text box (so keys like R don't restart the game)
    public static bool IsTyping()
    {
        if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null) return false;
        InputField field = EventSystem.current.currentSelectedGameObject.GetComponent<InputField>();
        return field != null && field.isFocused;
    }

    // A one-line text box for typing a name
    public static InputField MakeInput(Transform parent, string placeholder, int characterLimit)
    {
        GameObject go = new GameObject("Name Input", typeof(RectTransform), typeof(Image), typeof(InputField));
        go.transform.SetParent(parent, false);
        Image bg = go.GetComponent<Image>();
        bg.color = new Color(0.1f, 0.13f, 0.18f, 1f);

        Text hint = Label(go.transform, placeholder, 36, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.35f));
        Stretch(hint.rectTransform);
        Text text = Label(go.transform, "", 40, TextAnchor.MiddleCenter, Gold);
        text.resizeTextForBestFit = false;
        text.supportRichText = false;
        Stretch(text.rectTransform);

        InputField field = go.GetComponent<InputField>();
        field.textComponent = text;
        field.placeholder = hint;
        field.characterLimit = characterLimit;
        field.lineType = InputField.LineType.SingleLine;
        field.caretColor = Gold;
        field.customCaretColor = true;
        return field;
    }

    public static void Select(Button button)
    {
        if (EventSystem.current != null && button != null)
        {
            EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }

    // Shared text for the How to Play screen (main menu and pause menu)
    public const string HowToPlayText =
        "<b><color=#9FD3FF>GOAL</color></b>\n" +
        "Grab winter supplies in the shopping centre and reach the EXIT on the right\n" +
        "with at least 100 points before the 5 minutes run out.\n\n" +
        "<b><color=#9FD3FF>CONTROLS</color></b>\n" +
        "WASD - move        SPACE (or E) - pick up        Q - drop last item        Esc - pause\n\n" +
        "<b><color=#9FD3FF>NO RISK? NO REWARD!</color></b>\n" +
        "Every item makes noise. Noise brings new zombies faster and pulls nearby zombies to it.\n" +
        "The ring on the floor shows how far the noise goes: zombies inside it heard you.\n" +
        "Zombies only chase you when they SEE you. Break line of sight behind shelves to lose them.\n" +
        "A heavy bag slows you down: 0-5 kg normal, 5-10 kg 80%, 10-15 kg 70%. Max 15 kg.\n" +
        "Too slow? Press Q to drop the last item you took (you lose its points).\n" +
        "Empty cans on the floor are traps: step on one and every zombie hears it.\n" +
        "Energy drink: no points, but 3 seconds of extra speed. New ones keep appearing.\n" +
        "The rarest items (sleeping bag, jacket, medicine) appear near the zombie door.\n" +
        "Medicine gives you 1 extra life: a zombie hit uses it instead of killing you.\n" +
        "Escape with 100+ points to get your name on the RANKING.\n\n" +
        "<b><color=#FF8080>YOU LOSE IF</color></b>\n" +
        "a zombie touches you with no lives left, or time runs out.\n" +
        "The EXIT only opens with 100+ points.";
}

// Short messages at the bottom of the screen ("+20 Boots", "CLANG!")
public static class HudMessage
{
    public static readonly Color Good = new Color(0.6f, 1f, 0.6f, 1f);
    public static readonly Color Bad = new Color(1f, 0.5f, 0.45f, 1f);
    public static readonly Color Gold = new Color(1f, 0.82f, 0.35f, 1f);

    public static event Action<string, Color> OnMessage;

    public static void Show(string text, Color color)
    {
        OnMessage?.Invoke(text, color);
    }
}
