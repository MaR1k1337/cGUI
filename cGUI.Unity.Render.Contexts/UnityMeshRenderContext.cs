using cGUI.Render.Abstraction;
using cGUI.Unity.Render.Abstraction;
using System.Collections.Generic;

namespace cGUI.Unity.Render.Contexts;

public sealed class UnityMeshRenderContext : IMeshRenderContext<UnityMeshData>
{
    private readonly List<UnityMeshData> m_Meshes;
    private readonly List<Vertex> m_Vertices;
    private readonly List<int> m_Indices;

    public UnityMeshRenderContext() : this(4, 12, 16) { }

    public UnityMeshRenderContext(int meshCapacity, int vertexCapacity, int indexCapacity)
    {
        m_Meshes = new List<UnityMeshData>(meshCapacity);
        m_Vertices = new List<Vertex>(vertexCapacity);
        m_Indices = new List<int>(indexCapacity);
    }

    public List<UnityMeshData> Meshes => m_Meshes;

    public int MeshesCount => m_Meshes.Count;

    public int VerticiesCount => m_Vertices.Count;

    public int IndiciesCount => m_Indices.Count;

    public List<Vertex> Vertices => m_Vertices;

    public List<int> Indicies => m_Indices;

    public void Clear()
    {
        m_Meshes.Clear();
        m_Vertices.Clear();
        m_Indices.Clear();
    }
}