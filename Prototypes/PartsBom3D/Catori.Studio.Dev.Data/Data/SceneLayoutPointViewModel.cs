using System;
using System.Collections.Generic;
using System.Text;

namespace Catori.Studio.Dev.Data.Data
{
    public class SceneLayoutPointViewModel : ViewmodelBase
    {
        private long _locationLayoutPointId;
        private long _sceneGeometryId;
        private long _locationId;
        private int _pointIndex;
        private string? _pointRole;
        private double _x;
        private double _y;
        private double _z;
        private ViewLayoutSegmentKind _segmentKind = ViewLayoutSegmentKind.Line;
        private double? _control1X;
        private double? _control1Y;
        private double? _control2X;
        private double? _control2Y;
        private double? _rotationDegrees;

        public long ViewLayoutPointId { get => _locationLayoutPointId; set => SetProperty(ref _locationLayoutPointId, value); }
        public long SceneGeometryId { get => _sceneGeometryId; set => SetProperty(ref _sceneGeometryId, value); }
        public long ViewId { get => _locationId; set => SetProperty(ref _locationId, value); }
        public int PointIndex { get => _pointIndex; set => SetProperty(ref _pointIndex, value); }
        public string? PointRole { get => _pointRole; set => SetProperty(ref _pointRole, value); }
        public double X { get => _x; set => SetProperty(ref _x, value); }
        public double Y { get => _y; set => SetProperty(ref _y, value); }
        public double Z { get => _z; set => SetProperty(ref _z, value); }
        public ViewLayoutSegmentKind SegmentKind { get => _segmentKind; set => SetProperty(ref _segmentKind, value); }
        public double? Control1X { get => _control1X; set => SetProperty(ref _control1X, value); }
        public double? Control1Y { get => _control1Y; set => SetProperty(ref _control1Y, value); }
        public double? Control2X { get => _control2X; set => SetProperty(ref _control2X, value); }
        public double? Control2Y { get => _control2Y; set => SetProperty(ref _control2Y, value); }
        public double? RotationDegrees { get => _rotationDegrees; set => SetProperty(ref _rotationDegrees, value); }
    }
    public enum ViewLayoutSegmentKind
    {
        Line,
        QuadraticBezier,
        CubicBezier
    }
}
