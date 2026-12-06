namespace ModelDesignerSharpDX.InternalPaths;
public sealed record ControlInternalPathLogEntry(DateTimeOffset Timestamp, ControlInternalPathEvent Context, string Message, bool IsKeyframe);
