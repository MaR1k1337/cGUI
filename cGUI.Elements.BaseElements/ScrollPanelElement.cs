using System.Collections.Generic;
using cGUI.Abstraction.Interfaces;
using cGUI.Abstraction.Structs;
using cGUI.Assert;
using cGUI.Elements.Globals;
using cGUI.Elements.Models;
using cGUI.Event.Abstraction;
using cGUI.Events.Models.Input;
using cGUI.Events.Models.Layout;
using cGUI.Events.Models.Render;
using cGUI.Layout.Abstraction;
using cGUI.Math;
using cGUI.Render.Abstraction;
using cGUI.Unity.Render.Abstraction;
using cGUI.Unity.Render.Contexts;
using cGUI.Unity.Render.Extensions;
using cGUI.Visual;
using UnityEngine;

namespace cGUI.Elements.BaseElements;

public class ScrollPanelElement : VisualContainer<VisualElement>, IEventHandler<RenderEvent>, IEventMicroController<RenderEvent>, IEventHandler<LayoutEvent>, IEventMicroController<LayoutEvent>, IEventHandler<PostLayoutEvent>, IEventHandler<PreRenderEvent>, IScrollable, IEventsHandler
{
    private readonly GUIColor[] m_Color;
    private readonly IMeshRenderContext<UnityMeshData> m_Context = new UnityMeshRenderContext(1, 4, 6);
    private LayoutNode m_Node;
    private bool m_IsMeshDirty = true;
    private GUIRectangle m_LastDrawBounds;
    private Material? m_LastMaterial;

    public readonly IElementLayout m_ChildLayout = new Layout.ElementLayout();

    public float PaddingLeft { get; set; }
    public float PaddingTop { get; set; }
    public float PaddingRight { get; set; }
    public float PaddingBottom { get; set; }

    public bool SupportsScroll { get; set; } = true;
    public float ScrollY { get; set; } = 0f;
    public float MaxScroll { get; set; } = 0f;

    public ScrollPanelElement(string id, ElementOption options, float padding = 0f) : base(id)
    {
        GUIAssert.IsNull(options.DesiredRect, $"DesiredRect is null in {id}");
        GUIAssert.IsNull(options.Color, $"Color is null in {id}");

        PaddingLeft = PaddingTop = PaddingRight = PaddingBottom = padding;
        IsActive = true;
        IsHittable = false;

        m_Color = options.Color.ToQuadColors();
        m_Node = new LayoutNode(this, options.DesiredRect, options.LayoutOptions);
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

    public void SetColor(GUIColor color)
    {
        if (m_Color[0].Equals(color) && m_Color[1].Equals(color) && m_Color[2].Equals(color) && m_Color[3].Equals(color))
            return;

        m_Color[0] = color;
        m_Color[1] = color;
        m_Color[2] = color;
        m_Color[3] = color;
        m_IsMeshDirty = true;
    }

    public void SetColor(GUIColor[] colorQuad)
    {
        if (colorQuad != null && colorQuad.Length == 4)
        {
            if (m_Color[0].Equals(colorQuad[0]) && m_Color[1].Equals(colorQuad[1]) && m_Color[2].Equals(colorQuad[2]) && m_Color[3].Equals(colorQuad[3]))
                return;

            m_Color[0] = colorQuad[0];
            m_Color[1] = colorQuad[1];
            m_Color[2] = colorQuad[2];
            m_Color[3] = colorQuad[3];
            m_IsMeshDirty = true;
        }
    }

    public void ConstrainScroll()
    {
        ScrollY = GUIMath.Clamp(ScrollY, 0f, MaxScroll);
    }

    public bool IsElementClipped(VisualElement element)
    {
        if (element == null) return false;
        float viewTop = Bounds.Y + Bounds.Height - PaddingTop;
        float viewBottom = Bounds.Y + PaddingBottom;

        GUIRectangle elBounds = element.Bounds;
        float elTop = elBounds.Y + elBounds.Height;
        float elBottom = elBounds.Y;

        return elBottom >= viewTop || elTop <= viewBottom;
    }

    void IEventsHandler.HandleEvents<TEvent>(in TEvent reason)
    {
        if (this is IEventMicroController<TEvent> selfMicroController && !selfMicroController.GetEvent(reason))
            return;

        if (this is IEventHandler<TEvent> containerHandler)
            containerHandler.Handle(reason);

        bool shouldClip = SupportsScroll && (
            typeof(TEvent) == typeof(PreRenderEvent) ||
            typeof(TEvent) == typeof(RenderEvent) ||
            typeof(TEvent) == typeof(MouseMoveEvent) ||
            typeof(TEvent) == typeof(MouseKeyDownEvent) ||
            typeof(TEvent) == typeof(MouseKeyUpEvent));

        int count = Count;
        for (int i = 0; i < count; i++)
        {
            var element = Find(i);
            if (element == null) continue;

            if (shouldClip && IsElementClipped(element))
                continue;

            if (element is IEventMicroController<TEvent> microController && !microController.GetEvent(reason))
                continue;

            if (element is IEventsHandler childContainer)
                childContainer.HandleEvents(in reason);
            else if (element is IEventHandler<TEvent> elementHandler)
                elementHandler.Handle(reason);
        }
    }

    bool IEventHandler<RenderEvent>.Handle(RenderEvent reason)
    {
        reason.Render.PushMesh(m_Context);
        return IsActive;
    }

    bool IEventHandler<LayoutEvent>.Handle(LayoutEvent reason)
    {
        reason.Layout.PushNode(m_Node);
        return IsActive;
    }

    bool IEventHandler<PostLayoutEvent>.Handle(PostLayoutEvent reason)
    {
        var localContext = new LayoutContext
        {
            ParentRect = Bounds,
            RemainingRect = new GUIRectangle(
                Bounds.X + PaddingLeft,
                Bounds.Y + PaddingBottom,
                Bounds.Width - PaddingLeft - PaddingRight,
                Bounds.Height - PaddingTop - PaddingBottom
            ),
            CurrentOffset = new GUIVector2(0, 0),
            ElementsLeft = 0
        };

        m_ChildLayout.PerformLayout(localContext, overrideElementsCount: true);

        if (SupportsScroll)
        {
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            bool hasChildren = false;

            for (int i = 0; i < Count; i++)
            {
                var child = Find(i);
                if (child == null || !child.IsActive) continue;
                hasChildren = true;
                if (child.Bounds.Y < minY) minY = child.Bounds.Y;
                if (child.Bounds.Y + child.Bounds.Height > maxY) maxY = child.Bounds.Y + child.Bounds.Height;
            }

            float viewportHeight = Bounds.Height - PaddingTop - PaddingBottom;
            float viewTop = Bounds.Y + Bounds.Height - PaddingTop;
            float contentHeight = hasChildren ? (viewTop - minY + 40f) : 0f;
            MaxScroll = GUIMath.Max(0f, contentHeight - viewportHeight);
            ScrollY = GUIMath.Clamp(ScrollY, 0f, MaxScroll);

            if (ScrollY > 0f)
            {
                for (int i = 0; i < Count; i++)
                {
                    var child = Find(i);
                    if (child == null) continue;
                    child.Bounds = new GUIRectangle(
                        child.Bounds.X,
                        child.Bounds.Y + ScrollY,
                        child.Bounds.Width,
                        child.Bounds.Height
                    );
                }
            }
        }

        return IsActive;
    }

    bool IEventHandler<PreRenderEvent>.Handle(PreRenderEvent reason)
    {
        GUIRectangle drawBounds = ClippingUtility.GetClippedBounds(this, Bounds);
        Material? material = GUIGlobals.GlobalMaterial;

        if (!m_IsMeshDirty && drawBounds.Equals(m_LastDrawBounds) && ReferenceEquals(material, m_LastMaterial))
            return IsActive;

        m_Context.Clear();
        if (drawBounds.Width > 0 && drawBounds.Height > 0)
        {
            var meshData = new UnityMeshData(material!);
            m_Context.AddRect(drawBounds, m_Color[0], m_Color[1], m_Color[2], m_Color[3], ref meshData);
        }

        m_LastDrawBounds = drawBounds;
        m_LastMaterial = material;
        m_IsMeshDirty = false;
        return IsActive;
    }

    bool IEventMicroController<RenderEvent>.GetEvent(RenderEvent reason) => IsActive;
    bool IEventMicroController<LayoutEvent>.GetEvent(LayoutEvent reason) => IsActive;
}
