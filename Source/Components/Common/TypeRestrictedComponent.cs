namespace Celeste.Mod.aonHelper.Components;

// having another generic parameter is unnecessary but blehhh
public class TypeRestrictedComponent<TSelf, TEntity>(bool active, bool visible) : Component(active, visible)
    where TSelf : TypeRestrictedComponent<TSelf, TEntity>
    where TEntity : Entity
{
    public new TEntity Entity => EntityAs<TEntity>();
    
    public override void Added(Entity entity)
    {
        if (entity is not TEntity)
            throw new InvalidOperationException($"{typeof(TSelf)} added to non-{typeof(TEntity)} entity!");
        
        base.Added(entity);
    }
}
