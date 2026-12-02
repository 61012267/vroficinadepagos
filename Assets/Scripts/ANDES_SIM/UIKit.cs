using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Constructor de interfaz UGUI en World Space (HUD flotante, paneles, botones mirables).
/// 1 unidad de canvas = MmPerUnit milímetros. Los textos usan la fuente integrada de Unity (nítida y sin dependencias).
/// </summary>
public static class UIKit
{
    public const float MmPerUnit = 2.6f;
    static Font _font;

    public static Font Font
    {
        get
        {
            if (_font == null)
            {
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 32);
            }
            return _font;
        }
    }

    public static Canvas WorldCanvas(string name, Transform parent, Vector2 sizeUnits, float mmPerUnit = MmPerUnit)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 3f;
        scaler.referencePixelsPerUnit = 100f;
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = sizeUnits;
        rt.localScale = Vector3.one * (mmPerUnit * 0.001f);
        return canvas;
    }

    static RectTransform NewRect(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static Image Box(Transform parent, string name, Vector2 pos, Vector2 size, Color color, Sprite sprite = null)
    {
        var rt = NewRect(name, parent, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite != null ? sprite : AndesGfx.RoundRect;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Image Outline(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        var img = Box(parent, name, pos, size, color, AndesGfx.RoundRectOutline);
        return img;
    }

    public static Image Icon(Transform parent, string name, AndesGfx.Icon icon, Vector2 pos, float size, Color color)
    {
        var rt = NewRect(name, parent, pos, new Vector2(size, size));
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = AndesGfx.GetIcon(icon);
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor anchor,
                             Vector2 pos, Vector2 box, FontStyle style = FontStyle.Normal, bool wrap = true)
    {
        var rt = NewRect(name, parent, pos, box);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = anchor;
        t.fontStyle = style;
        t.supportRichText = true;
        t.raycastTarget = false;
        t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = 1.05f;
        return t;
    }

    /// <summary>Botón mirable: el relleno se carga durante 1.1 s y activa la acción.</summary>
    public static GazeInteractable Button(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color accent,
                                          AndesGfx.Icon? icon, Action onActivate, int fontSize = 26, string hoverLabel = null)
    {
        var rt = NewRect(name, parent, pos, size);
        var go = rt.gameObject;
        go.AddComponent<CanvasGroup>();

        var col = go.AddComponent<BoxCollider>();
        col.size = new Vector3(size.x, size.y, 14f);
        col.center = new Vector3(0f, 0f, -4f);

        Box(rt, "bg", Vector2.zero, size, new Color(0.03f, 0.07f, 0.11f, 0.94f));
        var fill = Box(rt, "fill", Vector2.zero, size - new Vector2(8f, 8f), accent.A(0.55f), AndesGfx.Square);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 0f;
        Outline(rt, "outline", Vector2.zero, size, accent);

        float textX = 0f;
        float textW = size.x - 24f;
        if (icon.HasValue)
        {
            float isz = Mathf.Min(size.y - 22f, fontSize * 1.5f);
            Icon(rt, "icon", icon.Value, new Vector2(-size.x * 0.5f + 16f + isz * 0.5f, 0f), isz, accent);
            textX = (isz + 12f) * 0.5f;
            textW = size.x - isz - 44f;
        }
        Label(rt, "label", label, fontSize, Color.white, TextAnchor.MiddleCenter, new Vector2(textX, 0f), new Vector2(textW, size.y - 6f), FontStyle.Bold);

        var gi = go.AddComponent<GazeInteractable>();
        gi.label = hoverLabel ?? label;
        gi.fillImage = fill;
        gi.onActivate = onActivate;
        gi.hoverScale = true;
        return gi;
    }

    public static void SetButtonLabel(GazeInteractable b, string label)
    {
        var t = b.transform.Find("label");
        if (t != null) { var tx = t.GetComponent<Text>(); if (tx != null) tx.text = label; }
    }

    public static void SetButtonAccent(GazeInteractable b, Color accent)
    {
        foreach (var n in new[] { "fill", "outline", "icon" })
        {
            var t = b.transform.Find(n);
            if (t == null) continue;
            var im = t.GetComponent<Image>();
            if (im == null) continue;
            im.color = n == "fill" ? accent.A(0.55f) : accent;
        }
    }
}
