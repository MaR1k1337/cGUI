using cGUI.Abstraction.Structs;
using cGUI.Abstraction.Interfaces;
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
using cGUI.Visual;
using UnityEngine;

namespace cGUI.Elements.BaseElements;

public class PanelElement : VisualContainer<BaseElement>, IEventHandler<RenderEvent>, IEventMicroController<RenderEvent>, IEventHandler<LayoutEvent>, IEventMicroController<LayoutEvent>, IEventHandler<PreRenderEvent>
{
    private readonly GUIColor[] m_Color;
    private readonly IMeshRenderContext<UnityMeshData> m_Context = new UnityMeshRenderContext(1, 4, 6);
    private LayoutNode m_Node;
    private bool m_IsMeshDirty = true;
    private GUIRectangle m_LastDrawBounds;
    private Material? m_LastMaterial;

    public PanelElement(string id, ElementOption options) : base(id)
    {
        GUIAssert.IsNull(options.DesiredRect, $"DesiredRect is null in {id}");
        GUIAssert.IsNull(options.Color, $"Color is null in {id}");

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
