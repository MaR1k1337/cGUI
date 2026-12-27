using cGUI.Abstraction.Structs;
using cGUI.Render.Abstraction;
using cGUI.Unity.Render.Abstraction;
using cGUI.Unity.Render.Contexts;
using UnityEngine;

namespace cGUI.Unity.Render;

public sealed class UnityMeshRender(IRenderGraphics<IMeshRenderContext<UnityMeshData>> renderGraphics) : IRender<IMeshRenderContext<UnityMeshData>>
{
    private IRenderGraphics<IMeshRenderContext<UnityMeshData>> m_RenderGraphics = renderGraphics;
    private readonly UnityMeshRenderContext m_Buffer = new(16, 256, 384);
    private bool m_HasCustomOrder;

    public void PushMesh(IMeshRenderContext<UnityMeshData> ctx)
    {
        if (ctx == null || ctx.MeshesCount == 0 || ctx.VerticiesCount == 0 || ctx.IndiciesCount == 0)
            return;

        int baseVtx = m_Buffer.VerticiesCount;
        int baseIdx = m_Buffer.IndiciesCount;

        var srcVertices = ctx.Vertices;
        var dstVertices = m_Buffer.Vertices;
        int vtxCount = srcVertices.Count;
        int requiredVtxCap = baseVtx + vtxCount;
        if (dstVertices.Capacity < requiredVtxCap)
            dstVertices.Capacity = requiredVtxCap;

        for (int i = 0; i < vtxCount; i++)
            dstVertices.Add(srcVertices[i]);

        var srcIndices = ctx.Indicies;
        var dstIndices = m_Buffer.Indicies;
        int idxCount = srcIndices.Count;
        int requiredIdxCap = baseIdx + idxCount;
        if (dstIndices.Capacity < requiredIdxCap)
            dstIndices.Capacity = requiredIdxCap;

        if (baseVtx == 0)
        {
            for (int i = 0; i < idxCount; i++)
                dstIndices.Add(srcIndices[i]);
        }
        else
        {
            for (int i = 0; i < idxCount; i++)
                dstIndices.Add(srcIndices[i] + baseVtx);
        }

        var srcMeshes = ctx.Meshes;
        var dstMeshes = m_Buffer.Meshes;
        int meshCount = srcMeshes.Count;

        for (int i = 0; i < meshCount; i++)
        {
            var mesh = srcMeshes[i];
            mesh.VerticesOffset += baseVtx;
            mesh.IndiciesOffset += baseIdx;

            if (mesh.Order != 0)
                m_HasCustomOrder = true;

            int dstCount = dstMeshes.Count;
            if (dstCount > 0)
            {
                var last = dstMeshes[dstCount - 1];
                if (mesh.Order < last.Order)
                    m_HasCustomOrder = true;

                if (CanBatch(in last, in mesh) &&
                    last.VerticesOffset + last.VerticiesCount == mesh.VerticesOffset &&
                    last.IndiciesOffset + last.IndicesCount == mesh.IndiciesOffset)
                {
                    last.VerticiesCount += mesh.VerticiesCount;
                    last.IndicesCount += mesh.IndicesCount;
                    dstMeshes[dstCount - 1] = last;
                    continue;
                }
            }

            dstMeshes.Add(mesh);
        }
    }

    public void PushRenderGraphics(IRenderGraphics<IMeshRenderContext<UnityMeshData>> graphics) => m_RenderGraphics = graphics;

    public void ProcessBuffer()
    {
        if (m_Buffer.MeshesCount == 0 || m_Buffer.VerticiesCount == 0 || m_Buffer.IndiciesCount == 0)
        {
            m_Buffer.Clear();
            m_HasCustomOrder = false;
            return;
        }

        if (m_HasCustomOrder && m_Buffer.MeshesCount > 1)
            StableSortByOrder(m_Buffer.Meshes);

        m_RenderGraphics.SetViewProjection(new(0, 0, Screen.width, Screen.height));
        m_RenderGraphics.Process(m_Buffer);
        m_RenderGraphics.ExecuteBuffer();
        m_Buffer.Clear();
        m_HasCustomOrder = false;
    }

    public void ReplayBuffer()
    {
        if (m_RenderGraphics is UnityMeshRenderGraphics unityGraphics && unityGraphics.HasCachedMesh)
        {
            m_RenderGraphics.SetViewProjection(new(0, 0, Screen.width, Screen.height));
            unityGraphics.Replay();
            m_RenderGraphics.ExecuteBuffer();
        }
    }

    public void Dispose()
    {
        m_RenderGraphics.Dispose();
    }

    private static bool CanBatch(in UnityMeshData a, in UnityMeshData b)
    {
        return a.Topology == MeshTopology.Triangles &&
               b.Topology == MeshTopology.Triangles &&
               a.Order == b.Order &&
               ReferenceEquals(a.Material, b.Material) &&
               ReferenceEquals(a.MaterialProperties, b.MaterialProperties) &&
               a.Rotation.x == b.Rotation.x &&
               a.Rotation.y == b.Rotation.y &&
               a.Rotation.z == b.Rotation.z &&
               a.Rotation.w == b.Rotation.w &&
               AreMaskRectsEqual(a.MaskRect, b.MaskRect);
    }

    private static bool AreMaskRectsEqual(GUIRectangle? a, GUIRectangle? b)
    {
        if (!a.HasValue && !b.HasValue) return true;
        if (!a.HasValue || !b.HasValue) return false;
        return a.GetValueOrDefault().Equals(b.GetValueOrDefault());
    }

    private static void StableSortByOrder(System.Collections.Generic.List<UnityMeshData> meshes)
    {
        for (int i = 1; i < meshes.Count; i++)
        {
            var current = meshes[i];
            int j = i - 1;
            while (j >= 0 && meshes[j].Order > current.Order)
            {
                meshes[j + 1] = meshes[j];
                j--;
            }
            meshes[j + 1] = current;
        }
    }
}
