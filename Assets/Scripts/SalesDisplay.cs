using UnityEngine;
using UnityEngine.UI;

internal sealed class SalesDisplay
{
    readonly Text totals, prompt;
    int lastStock = -1;

    public SalesDisplay(Transform owner)
    {
        var root = new GameObject("Торговля", typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(owner, false);
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        totals = Panel(root.transform, "Касса", Vector2.one, new Vector2(-24, -24),
            new Vector2(340, 54), new Color32(255, 202, 115, 255));
        prompt = Panel(root.transform, "Заказ", new Vector2(.5f, 0), new Vector2(0, 30),
            new Vector2(740, 84), Color.white);
    }

    static Text Panel(Transform parent, string name, Vector2 anchor, Vector2 position,
        Vector2 size, Color color)
    {
        var background = new GameObject(name, typeof(RectTransform), typeof(Image));
        var panel = (RectTransform)background.transform;
        panel.SetParent(parent, false);
        panel.anchorMin = panel.anchorMax = panel.pivot = anchor;
        panel.anchoredPosition = position;
        panel.sizeDelta = size;
        background.GetComponent<Image>().color = new Color32(20, 33, 38, 225);
        var label = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(panel, false);
        label.rectTransform.sizeDelta = size - new Vector2(16, 4);
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.alignment = TextAnchor.MiddleCenter;
        label.fontSize = 23;
        label.fontStyle = FontStyle.Bold;
        label.color = color;
        return label;
    }

    public void Show(int stock, int revenue, string message)
    {
        if (stock != lastStock)
        {
            totals.text = $"Ёлки   {stock}     •     Касса   {revenue} ₽";
            lastStock = stock;
        }
        prompt.text = message;
    }
}
