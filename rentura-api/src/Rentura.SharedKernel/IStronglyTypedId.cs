namespace Rentura.SharedKernel;

public interface IStronglyTypedId<TSelf>
    where TSelf : struct, IStronglyTypedId<TSelf>
{
    Guid Value { get; }

    static abstract TSelf New();

    static abstract TSelf From(Guid value);
}
