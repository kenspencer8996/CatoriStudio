using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.Data;
namespace Catori.Studio.Dev.ViewModels;

public sealed class RouteSceneViewModel : ViewmodelBase
{
    private long _routeSceneId;
    public long RouteSceneId { get=>_routeSceneId;set=>SetProperty(ref _routeSceneId,value); }
    private long _routeId;
    public long RouteId { get=>_routeId;set=>SetProperty(ref _routeId,value); }
    private long _layoutSceneId;
    public long LayoutSceneId { get=>_layoutSceneId;set=>SetProperty(ref _layoutSceneId,value); }
    private long _sequence;
    public long Sequence { get=>_sequence;set=>SetProperty(ref _sequence,value); }
    public static RouteSceneViewModel FromEntity(RouteSceneEntity entity)=>new()
    {
        RouteSceneId=entity.RouteSceneId,
        RouteId=entity.RouteId,
        LayoutSceneId=entity.LayoutSceneId,
        Sequence=entity.Sequence,
    };
    public RouteSceneEntity ToEntity()=>new()
    {
        RouteSceneId=RouteSceneId,
        RouteId=RouteId,
        LayoutSceneId=LayoutSceneId,
        Sequence=Sequence,
    };
}
