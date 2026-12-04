using System;
using System.Collections.Generic;
using System.Threading;

public sealed class ABLease
{
    private readonly SynchronizationContext _context = SynchronizationContext.Current;
    private readonly Dictionary<string, object> _resources = new();

    public void Attach(string name, object asset)
    {
        _resources.Add(name, asset);
    }

    ~ABLease()
    {
        _context.Post(static state =>
        {
            var dic = (Dictionary<string, object>)state;

            foreach(var key in dic.Keys)
            {
                ResMgr.Instance.Release(key);
            }

            dic.Clear();
            
        }, _resources);
    }
}