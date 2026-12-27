using System.Collections.Generic;
using cGUI.Abstraction.Structs;
using cGUI.Render.Abstraction;
using cGUI.Unity.Render.Abstraction;
using UnityEngine;
using UnityEngine.Rendering;

namespace cGUI.Unity.Render;

public sealed class UnityMeshRenderGraphics : IRenderGraphics<IMeshRenderContext<UnityMeshData>>
{
    private static readonly VertexAttributeDescriptor[] m_VertexAttributes =
    [
        new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 2),
        new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 1)
    ];

    private readonly CommandBuffer m_Buffer = new() { name = nameof(UnityMeshRenderGraphics) };
    private readonly List<SubMeshDescriptor> m_SubMeshDescriptors = new(16);

    private Mesh? m_Mesh;
    private int m_VertexCapacity;
    private int m_IndexCapacity;

    private GUIRectangle m_LastViewportRect;
    private Matrix4x4 m_CachedOrtho;
    private bool m_HasCachedOrtho;

    public void Process(IMeshRenderContext<UnityMeshData> ctx)
    {
        const MeshUpdateFlags MESH_UPDATE_FLAGS =
            MeshUpdateFlags.DontNotifyMeshUsers |
            MeshUpdateFlags.DontRecalculateBounds |
            MeshUpdateFlags.DontResetBoneBounds |
            MeshUpdateFlags.DontValidateIndices;

        int vtxCount = ctx.VerticiesCount;
        int idxCount = ctx.IndiciesCount;
        int count = ctx.MeshesCount;
        if (count == 0 || vtxCount == 0 || idxCount == 0)
            return;

        if (m_Mesh == null)
        {
            m_Mesh = new Mesh();
            m_Mesh.MarkDynamic();
            m_VertexCapacity = 0;
            m_IndexCapacity = 0;
        }

        if (vtxCount > m_VertexCapacity)
        {
            int newCap = m_VertexCapacity == 0 ? 256 : m_VertexCapacity * 2;
            if (newCap < vtxCount) newCap = vtxCount;
            m_VertexCapacity = newCap;
            m_Mesh.SetVertexBufferParams(m_VertexCapacity, m_VertexAttributes);
        }

        if (idxCount > m_IndexCapacity)
        {
            int newCap = m_IndexCapacity == 0 ? 384 : m_IndexCapacity * 2;
            if (newCap < idxCount) newCap = idxCount;
            m_IndexCapacity = newCap;
            m_Mesh.SetIndexBufferParams(m_IndexCapacity, IndexFormat.UInt32);
        }

        m_Mesh.SetVertexBufferData(ctx.Vertices, 0, 0, vtxCount, 0, MESH_UPDATE_FLAGS);
        m_Mesh.SetIndexBufferData(ctx.Indicies, 0, 0, idxCount, MESH_UPDATE_FLAGS);

        var meshes = ctx.Meshes;
        m_SubMeshDescriptors.Clear();
        for (int i = 0; i < count; i++)
        {
            UnityMeshData data = meshes[i];

            m_SubMeshDescriptors.Add(new SubMeshDescriptor
            {
                topology = data.Topology,
                baseVertex = 0,
                firstVertex = data.VerticesOffset,
                vertexCount = data.VerticiesCount,
                indexStart = data.IndiciesOffset,
                indexCount = data.IndicesCount
            });
        }

        m_Mesh.SetSubMeshes(m_SubMeshDescriptors, 0, count, MESH_UPDATE_FLAGS);
        m_Mesh.UploadMeshData(false);

        bool scissorActive = false;
        GUIRectangle activeScissor = default;

        for (int i = 0; i < count; i++)
        {
            UnityMeshData data = meshes[i];

            if (data.MaskRect.HasValue)
            {
                var mask = data.MaskRect.GetValueOrDefault();
                if (!scissorActive || !activeScissor.Equals(mask))
                {
                    m_Buffer.EnableScissorRect(new Rect(mask.X, mask.Y, mask.Width, mask.Height));
                    activeScissor = mask;
                    scissorActive = true;
                }
            }
            else if (scissorActive)
            {
                m_Buffer.DisableScissorRect();
                scissorActive = false;
            }

            Matrix4x4 matrix = IsIdentity(data.Rotation)
                ? Matrix4x4.identity
                : Matrix4x4.TRS(Vector3.zero, data.Rotation, Vector3.one);

            m_Buffer.DrawMesh(m_Mesh, matrix, data.Material, i, -1, data.MaterialProperties);
        }

        if (scissorActive)
            m_Buffer.DisableScissorRect();
    }

    public void SetViewProjection(in GUIRectangle rect)
    {
        if (!m_HasCachedOrtho || !m_LastViewportRect.Equals(rect))
        {
            m_LastViewportRect = rect;
            m_CachedOrtho = Matrix4x4.Ortho(rect.X, rect.Width, rect.Y, rect.Height, short.MinValue, short.MaxValue);
            m_HasCachedOrtho = true;
        }

        m_Buffer.SetViewProjectionMatrices(Matrix4x4.identity, GL.GetGPUProjectionMatrix(m_CachedOrtho, false));
    }

    public void ExecuteBuffer()
    {
        Graphics.ExecuteCommandBuffer(m_Buffer);
        m_Buffer.Clear();
    }

    public void Dispose()
    {
        if (m_Mesh != null)
        {
            UnityEngine.Object.Destroy(m_Mesh);
            m_Mesh = null;
        }

        m_VertexCapacity = 0;
        m_IndexCapacity = 0;
        m_Buffer.Release();
    }

    private static bool IsIdentity(Quaternion q)
        => q.x == 0f && q.y == 0f && q.z == 0f && q.w == 1f;
}