namespace EngineTrace.Domain;

//基类本身不能直接new，只能被继承，因此用关键字abstract
public abstract class Entity
{
    // 唯一标识：实体靠 Id 区分，而不是靠属性值
    // protected set：只有实体自己（及子类）能改，外部只能读
    public Guid Id { get; protected set; }

    protected Entity()
    {
        Id = Guid.NewGuid();
    }

    protected Entity(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Id 不能为空", nameof(id));

        Id = id;
    }

    // 相等性：类型相同且 Id 相同，就是同一个实体
    public override bool Equals(object? obj)
    {
        if (obj is not Entity other)
            return false;

        if (ReferenceEquals(this, other))
            return true;

        if (GetType() != other.GetType())
            return false;

        return Id == other.Id;
    }

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public static bool operator ==(Entity? left, Entity? right)
    {
        if (left is null)
            return right is null;

        return left.Equals(right);
    }

    public static bool operator !=(Entity? left, Entity? right) => !(left == right);
}
