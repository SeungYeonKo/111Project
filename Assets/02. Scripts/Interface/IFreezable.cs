public interface IFreezable
{
    bool IsFrozen { get; }
    void ApplyFreeze(float duration);
}