using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

internal static class MarketStartMenu
{
    public static GameObject Create(UnityAction onPlay)
    {
        var root = new GameObject("Market start menu", typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var events = EventSystem.current;
        if (!events)
        {
            var input = new GameObject("Menu input", typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            input.transform.SetParent(root.transform, false);
            events = input.GetComponent<EventSystem>();
        }

        var ink = new Color32(20, 33, 38, 244);
        var amber = new Color32(255, 188, 94, 255);
        var play = Rect(root.transform, "Play", 80, 76, 348, 60);
        var background = play.gameObject.AddComponent<Image>();
        var button = play.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        var colors = button.colors;
        colors.normalColor = amber;
        colors.highlightedColor = colors.selectedColor = new Color32(255, 210, 135, 255);
        colors.pressedColor = new Color32(225, 146, 57, 255);
        button.colors = colors;
        Label(Rect(play, "Caption", 0, 0, 348, 60), "Играть", 29, ink);
        button.onClick.AddListener(onPlay);
        events.SetSelectedGameObject(play.gameObject);
        return root;
    }

    static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    static void Label(RectTransform rect, string caption, int size, Color color)
    {
        var text = rect.gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.text = caption;
    }
}
