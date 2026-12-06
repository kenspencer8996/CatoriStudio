using System.Windows;
using CatoriShared.Keyframes;

namespace ViewDesignerUserControls.Controllers;

internal sealed record KeyframeMarkerTag(int Index, SceneKeyframeEntity Frame, Point Point);
