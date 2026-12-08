namespace CatoriInterfaces;
public interface IPathMotionObserver
{
    void BeginPathMotion();
    void AdvancePathMotion(double distance);
}
