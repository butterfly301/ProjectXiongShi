public interface IPool
{
    /// <summary>实例创建后调用一次，此时对象尚未激活。</summary>
    void OnPoolInit();

    /// <summary>每次取出时调用，在对象激活之前执行。</summary>
    void OnPoolGet();

    /// <summary>归还时调用，在对象停用之前执行。</summary>
    void OnPoolReturn();

    /// <summary>最终销毁前清理业务状态，GameObject 由对象池销毁。</summary>
    void OnPoolDestroy();
}
