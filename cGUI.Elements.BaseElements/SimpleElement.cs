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

public class SimpleElement : BaseElement, IEventHandler<PreRenderEvent>
{
    protected readonly GUIColor[] m_Color;
    protected readonly IMeshRenderContext<UnityMeshData> m_Context = new UnityMeshRenderContext(1, 4, 6);
    protected LayoutNode m_Node;
    protected bool m_IsMeshDirty = true;

    private GUIRectangle m_LastDrawBounds;
    private Material? m_LastMaterial;

    public SimpleElement(string id, ElementOption options) : base(id)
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
        BuildMeshIfDirty(m_Color, false);
        return IsActive;
    }

    protected void BuildMeshIfDirty(GUIColor[] colors, bool colorsChanged)
    {
        GUIRectangle drawBounds = ClippingUtility.GetClippedBounds(this, Bounds);
        Material? material = GUIGlobals.GlobalMaterial;

        if (!m_IsMeshDirty &&
            !colorsChanged &&
            drawBounds.Equals(m_LastDrawBounds) &&
            ReferenceEquals(material, m_LastMaterial))
        {
            return;
        }

        BuildMesh(colors, drawBounds, material);
    }

    protected void BuildMesh(GUIColor[] colors)
    {
        BuildMesh(colors, ClippingUtility.GetClippedBounds(this, Bounds), GUIGlobals.GlobalMaterial);
    }

    private void BuildMesh(GUIColor[] colors, GUIRectangle drawBounds, Material? material)
    {
        m_Context.Clear();

        if (drawBounds.Width > 0 && drawBounds.Height > 0)
        {
            var meshData = new UnityMeshData(material!);
            m_Context.AddRect(drawBounds, colors[0], colors[1], colors[2], colors[3], ref meshData);
        }

        m_LastDrawBounds = drawBounds;
        m_LastMaterial = material;
        m_IsMeshDirty = false;
    }
}
