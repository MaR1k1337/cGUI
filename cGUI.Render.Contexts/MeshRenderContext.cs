using cGUI.Render.Abstraction;
using System.Collections.Generic;

namespace cGUI.Render.Contexts;

public sealed class MeshRenderContext : IMeshRenderContext
{
    private readonly List<Vertex> m_Vertices;
    private readonly List<int> m_Indices;

    public MeshRenderContext() : this(12, 16) { }

    public MeshRenderContext(int vertexCapacity, int indexCapacity)
    {
        m_Vertices = new List<Vertex>(vertexCapacity);
        m_Indices = new List<int>(indexCapacity);
    }

    public List<Vertex> Vertices => m_Vertices;
    public List<int> Indicies => m_Indices;

    public int VerticiesCount => m_Vertices.Count;
    public int IndiciesCount => m_Indices.Count;

    public void AddIndex(int index) => m_Indices.Add(index);
    public void AddVertex(Vertex vertex) => m_Vertices.Add(vertex);
    public void Clear()
    {
        m_Indices.Clear();
        m_Vertices.Clear();
    }
}