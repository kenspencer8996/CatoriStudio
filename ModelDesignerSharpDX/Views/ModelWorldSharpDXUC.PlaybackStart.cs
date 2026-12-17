using ModelDesignerSharpDX.Controllers;

namespace ModelDesignerSharpDX.Views;

public partial class ModelWorldSharpDXUC
{
    public string PlaybackStatus => WorldStatusText.Text;

    public bool StartPathPlayback(bool all)
    {
        return new WorldPlaybackStartController(this).Start(all);
    }

    internal void BeginPlaybackInput()
    {
        startingPlayback = true;
        drawingPath = false;
        EditorViewer.Viewport.Cursor = null;
        WorldPathDetails.Focus();
    }

    internal void EndPlaybackInput()
    {
        startingPlayback = false;
    }
}
