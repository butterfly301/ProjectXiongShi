using System.Collections.Generic;
using UnityEngine;

namespace Config
{
    public sealed class ConfigMgr : BaseInstance<ConfigMgr>
    {
        private readonly List<IConfigTable> _tables = new List<IConfigTable>();

        public byte[] GetConfigBytes(string keyName)
        {
            TextAsset asset = ResMgr.Instance.LoadAssetSynchronously<TextAsset>(keyName);
            try
            {
                return asset.bytes;
            }
            finally
            {
                ResMgr.Instance.Release<TextAsset>(keyName);
            }
        }

        internal void Register(IConfigTable table)
        {
            _tables.Add(table);
        }

        internal void Remove(IConfigTable table)
        {
            _tables.Remove(table);
        }

        public void Clear()
        {
            while(_tables.Count > 0)
            {
                _tables[_tables.Count - 1].Destroy();
            }
        }

        public override void Destroy()
        {
            Clear();
            base.Destroy();
        }
    }
}
