namespace CatoriInterfaces;
public interface IKeyframeAnimatable
{
    void ExecuteKeyframe(string json);
    List<string> GetActions();
}
