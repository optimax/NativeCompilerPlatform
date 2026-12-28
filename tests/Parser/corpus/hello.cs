namespace Example;
public class Person(string name)
{
    public string Name { get; } = name;
    public string Describe() => $"Person: {Name}";
}
