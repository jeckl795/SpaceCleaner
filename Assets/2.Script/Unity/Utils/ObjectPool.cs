using System.Collections.Generic;

public class ObjectPool<T>
{
    public delegate T ObjectCreator();
    public delegate void ObjectActivator(T obj);
    public delegate void ObjectDisactivator(T obj);
    public Queue<T> pool = new Queue<T>();

    public ObjectCreator creator;
    public ObjectActivator activator;
    public ObjectDisactivator disactivator;

    public T Get()
    {
        if (pool.Count > 0)
        {
            T obj = pool.Dequeue();
            activator?.Invoke(obj);
            return obj;
        }
        else
        {
            T obj = creator();
            activator?.Invoke(obj);
            return obj;
        }
    }

    public void Release(T obj)
    {
        disactivator?.Invoke(obj);
        pool.Enqueue(obj);
    }
}