namespace Config
{
    public abstract class ConfigTable<T> : BaseInstance<T>, IConfigTable where T : class, new()
    {
        private bool _registered;

        protected override void Init()
        {
            try
            {
                Load();
            }
            catch
            {
                base.Destroy();
                throw;
            }

            ConfigMgr.Instance.Register(this);
            _registered = true;
        }

        public abstract void Load();

        protected abstract void Clear();

        public override void Destroy()
        {
            if(!_registered)
                return;

            Clear();
            ConfigMgr.Instance.Remove(this);
            _registered = false;
            base.Destroy();
        }
    }
}
