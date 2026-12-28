public interface IRepository<out T> { T Get(); }
public sealed class Repository<T>(T value) : IRepository<T>
{
    public T Get() => value;
}
