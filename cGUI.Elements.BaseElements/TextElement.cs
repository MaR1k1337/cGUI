using System;
using cGUI.Abstraction;
using cGUI.Abstraction.Interfaces;
using cGUI.Abstraction.Structs;
using cGUI.Assert;
using cGUI.Elements.Globals;
using cGUI.Elements.Models;
using cGUI.Event.Abstraction;
using cGUI.Events.Models.Layout;
using cGUI.Events.Models.Render;
using cGUI.Layout.Abstraction;
using cGUI.Math;
using cGUI.Render.Abstraction;
using cGUI.Unity.Render.Abstraction;
using cGUI.Unity.Render.Contexts;
using cGUI.Unity.Render.Extensions;
using UnityEngine;

namespace cGUI.Elements.BaseElements;

public class TextElement : BaseElement, IEventHandler<PreRenderEvent>
{
    private readonly IMeshRenderContext<UnityMeshData> m_Context = new UnityMeshRenderContext(2, 64, 96);
    private LayoutNode m_Node;
    private char[] m_TextBuffer = new char[256];
    private int m_TextLength = 0;

    private bool m_IsMeshDirty = true;
    private GUIRectangle m_LastBounds;
    private GUIRectangle m_LastDrawBounds;
    private float m_LastFontSize;
    private GUIColor m_LastTextColor;
    private Material? m_LastMaterial;
    private FontAtlas? m_LastFontAtlas;

    public FontAtlas FontAtlas { get; set; }
    public GUIColor TextColor { get; set; }
    public float FontSize { get; set; } = 14f;
    public Material? Material { get; set; }

    public TextElement(string id, ElementOption options, FontAtlas fontAtlas, string initialText = "") : base(id)
    {
        GUIAssert.IsNull(options.DesiredRect, $"DesiredRect is null in {id}");
        GUIAssert.IsNull(options.Color, $"Color is null in {id}");

        IsActive = true;
        IsHittable = false;

        FontAtlas = fontAtlas;
        TextColor = options.Color.ToQuadColors()[0];
        m_Node = new LayoutNode(this, options.DesiredRect, options.LayoutOptions);

        SetText(initialText);
    }

    public LayoutNode Node
    {
        get => m_Node;
        set => m_Node = value;
    }

    public void ClearContext()
    {
        m_Context.Clear();
        m_IsMeshDirty = true;
    }

    /// <summary>
    /// Sets text from string.
    /// </summary>
    public void SetText(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            if (m_TextLength != 0)
            {
                m_TextLength = 0;
                m_IsMeshDirty = true;
            }
            return;
        }

        if (text.Length == m_TextLength)
        {
            bool equal = true;
            for (int i = 0; i < text.Length; i++)
            {
                if (m_TextBuffer[i] != text[i])
                {
                    equal = false;
                    break;
                }
            }
            if (equal) return;
        }

        if (text.Length > m_TextBuffer.Length)
        {
            Array.Resize(ref m_TextBuffer, text.Length + 64);
        }

        text.CopyTo(0, m_TextBuffer, 0, text.Length);
        m_TextLength = text.Length;
        m_IsMeshDirty = true;
    }

    /// <summary>
    /// Sets text from character array without string allocation.
    /// </summary>
    public void SetText(char[] buffer, int length)
    {
        SetText(buffer, 0, length);
    }

    /// <summary>
    /// Sets text from character array range without string allocation.
    /// </summary>
    public void SetText(char[] buffer, int startIndex, int length)
    {
        if (buffer == null || length <= 0)
        {
            if (m_TextLength != 0)
            {
                m_TextLength = 0;
                m_IsMeshDirty = true;
            }
            return;
        }

        if (length == m_TextLength)
        {
            bool equal = true;
            for (int i = 0; i < length; i++)
            {
                if (m_TextBuffer[i] != buffer[startIndex + i])
                {
                    equal = false;
                    break;
                }
            }
            if (equal) return;
        }

        if (length > m_TextBuffer.Length)
        {
            Array.Resize(ref m_TextBuffer, length + 64);
        }

        Array.Copy(buffer, startIndex, m_TextBuffer, 0, length);
        m_TextLength = length;
        m_IsMeshDirty = true;
    }

    /// <summary>
    /// Formats integer into text buffer without string allocation (Zero-GC).
    /// </summary>
    public void SetText(int value)
    {
        if (value == 0)
        {
            if (m_TextLength == 1 && m_TextBuffer[0] == '0') return;
            m_TextBuffer[0] = '0';
            m_TextLength = 1;
            m_IsMeshDirty = true;
            return;
        }

        bool isNegative = value < 0;
        long val = isNegative ? -(long)value : value;

        int digits = 0;
        long temp = val;
        while (temp > 0)
        {
            digits++;
            temp /= 10;
        }

        if (isNegative) digits++;

        if (digits > m_TextBuffer.Length)
        {
            Array.Resize(ref m_TextBuffer, digits + 64);
        }

        bool changed = m_TextLength != digits;
        int index = digits - 1;
        while (val > 0)
        {
            char c = (char)('0' + (val % 10));
            if (m_TextBuffer[index] != c)
            {
                m_TextBuffer[index] = c;
                changed = true;
            }
            index--;
            val /= 10;
        }

        if (isNegative && m_TextBuffer[0] != '-')
        {
            m_TextBuffer[0] = '-';
            changed = true;
        }

        m_TextLength = digits;
        if (changed) m_IsMeshDirty = true;
    }

    /// <summary>
    /// Formats prefix + int + suffix into text buffer without heap allocations (Zero-GC).
    /// </summary>
    public void SetText(string? prefix, int value, string? suffix)
    {
        int pLen = prefix is { Length: > 0 } ? prefix.Length : 0;
        int sLen = suffix is { Length: > 0 } ? suffix.Length : 0;

        bool isNegative = value < 0;
        long val = isNegative ? -(long)value : value;
        int digits = (val == 0) ? 1 : 0;
        long temp = val;
        while (temp > 0)
        {
            digits++;
            temp /= 10;
        }
        if (isNegative) digits++;

        int totalLen = pLen + digits + sLen;
        if (totalLen > m_TextBuffer.Length)
        {
            Array.Resize(ref m_TextBuffer, totalLen + 64);
        }

        bool changed = m_TextLength != totalLen;

        for (int i = 0; i < pLen; i++)
        {
            char c = prefix![i];
            if (m_TextBuffer[i] != c)
            {
                m_TextBuffer[i] = c;
                changed = true;
            }
        }

        int numStart = pLen;
        if (val == 0)
        {
            if (m_TextBuffer[numStart] != '0')
            {
                m_TextBuffer[numStart] = '0';
                changed = true;
            }
        }
        else
        {
            int idx = numStart + digits - 1;
            while (val > 0)
            {
                char c = (char)('0' + (val % 10));
                if (m_TextBuffer[idx] != c)
                {
                    m_TextBuffer[idx] = c;
                    changed = true;
                }
                idx--;
                val /= 10;
            }
            if (isNegative && m_TextBuffer[numStart] != '-')
            {
                m_TextBuffer[numStart] = '-';
                changed = true;
            }
        }

        int suffixStart = numStart + digits;
        for (int i = 0; i < sLen; i++)
        {
            char c = suffix![i];
            if (m_TextBuffer[suffixStart + i] != c)
            {
                m_TextBuffer[suffixStart + i] = c;
                changed = true;
            }
        }

        m_TextLength = totalLen;
        if (changed) m_IsMeshDirty = true;
    }

    /// <summary>
    /// Combines prefix and string value into text buffer without heap allocations (Zero-GC).
    /// </summary>
    public void SetText(string? prefix, string? value)
    {
        int pLen = prefix is { Length: > 0 } ? prefix.Length : 0;
        int vLen = value is { Length: > 0 } ? value.Length : 0;
        int totalLen = pLen + vLen;

        if (totalLen > m_TextBuffer.Length)
        {
            Array.Resize(ref m_TextBuffer, totalLen + 64);
        }

        bool changed = m_TextLength != totalLen;
        for (int i = 0; i < pLen; i++)
        {
            char c = prefix![i];
            if (m_TextBuffer[i] != c)
            {
                m_TextBuffer[i] = c;
                changed = true;
            }
        }
        for (int i = 0; i < vLen; i++)
        {
            char c = value![i];
            if (m_TextBuffer[pLen + i] != c)
            {
                m_TextBuffer[pLen + i] = c;
                changed = true;
            }
        }

        m_TextLength = totalLen;
        if (changed) m_IsMeshDirty = true;
    }

    public override void OnRender(RenderEvent reason)
    {
        reason.Render.PushMesh(m_Context);
    }

    public override void OnLayout(LayoutEvent reason)
    {
        reason.Layout.PushNode(m_Node);
    }

    bool IEventHandler<PreRenderEvent>.Handle(PreRenderEvent reason)
    {
        GUIRectangle drawBounds = ClippingUtility.GetClippedBounds(this, Bounds);
        Material? activeMaterial = Material ?? GUIGlobals.GlobalMaterial;

        if (!m_IsMeshDirty &&
            Bounds.Equals(m_LastBounds) &&
            drawBounds.Equals(m_LastDrawBounds) &&
            FontSize == m_LastFontSize &&
            TextColor.Equals(m_LastTextColor) &&
            ReferenceEquals(activeMaterial, m_LastMaterial) &&
            ReferenceEquals(FontAtlas, m_LastFontAtlas))
        {
            return IsActive;
        }

        m_Context.Clear();
        m_LastBounds = Bounds;
        m_LastDrawBounds = drawBounds;
        m_LastFontSize = FontSize;
        m_LastTextColor = TextColor;
        m_LastMaterial = activeMaterial;
        m_LastFontAtlas = FontAtlas;
        m_IsMeshDirty = false;

        if (m_TextLength == 0 || FontAtlas == null) return IsActive;
        if (drawBounds.Width <= 0 || drawBounds.Height <= 0) return IsActive;

        var meshData = new UnityMeshData(activeMaterial!);
        float scale = FontSize > 0 ? FontSize / FontAtlas.FontSize : 1f;
        float currentX = Bounds.X;
        float currentY = Bounds.Y;

        for (int i = 0; i < m_TextLength; i++)
        {
            char ch = m_TextBuffer[i];
            if (ch == '\r') continue;
            if (ch == '\n')
            {
                currentX = Bounds.X;
                currentY -= FontAtlas.LineHeight * scale;
                continue;
            }

            if (!FontAtlas.TryGetCharacter(ch, out var fontChar)) continue;

            if (ch == ' ' || ch == '\t')
            {
                currentX += fontChar.AdvanceX * scale;
                continue;
            }

            float charW = fontChar.Width * scale;
            float charH = fontChar.Height * scale;
            if (charW <= 0f || charH <= 0f)
            {
                currentX += fontChar.AdvanceX * scale;
                continue;
            }

            float charX = currentX + fontChar.OffsetX * scale;
            float charY = currentY + fontChar.OffsetY * scale;

            var charRect = new GUIRectangle(charX, charY, charW, charH);

            // Scissor / clipping check for character rect vs drawBounds
            float cx1 = GUIMath.Max(charRect.X, drawBounds.X);
            float cy1 = GUIMath.Max(charRect.Y, drawBounds.Y);
            float cx2 = GUIMath.Min(charRect.X + charRect.Width, drawBounds.X + drawBounds.Width);
            float cy2 = GUIMath.Min(charRect.Y + charRect.Height, drawBounds.Y + drawBounds.Height);

            float cw = GUIMath.Max(0f, cx2 - cx1);
            float chHeight = GUIMath.Max(0f, cy2 - cy1);

            if (cw > 0 && chHeight > 0)
            {
                var clippedCharRect = new GUIRectangle(cx1, cy1, cw, chHeight);

                // Proportional UV clipping so letters don't squish when scrolling out of bounds
                float u1 = fontChar.UVRect.X + (cx1 - charX) / charW * fontChar.UVRect.Width;
                float v1 = fontChar.UVRect.Y + (cy1 - charY) / charH * fontChar.UVRect.Height;
                float u2 = fontChar.UVRect.X + (cx2 - charX) / charW * fontChar.UVRect.Width;
                float v2 = fontChar.UVRect.Y + (cy2 - charY) / charH * fontChar.UVRect.Height;

                var clippedUVRect = new GUIRectangle(u1, v1, u2 - u1, v2 - v1);
                m_Context.AddRectWithUV(clippedCharRect, clippedUVRect, TextColor, ref meshData);
            }

            currentX += fontChar.AdvanceX * scale;
        }

        return IsActive;
    }
}
