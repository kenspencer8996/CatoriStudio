using HelixToolkit.Wpf.SharpDX;

namespace ModelDesignerSharpDX.Services;

public sealed class SceneManager
{
    private readonly GroupModel3D root;

    public SceneManager(GroupModel3D root)
    {
        this.root = root;
    }

    public int Count => root.Children.Count;

    public void Add(Element3D element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (ReferenceEquals(element, root) || root.Children.Contains(element))
        {
            throw new ArgumentException("The object is already in this scene or is its root.", nameof(element));
        }
        root.Children.Add(element);
    }

    public bool Remove(Element3D element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return root.Children.Remove(element);
    }

    public void Clear()
    {
        root.Children.Clear();
    }
}
