using UnityEngine;

public abstract class PhonePageView : MonoBehaviour
{
    protected PhonePanel Panel { get; private set; }
    protected PhonePreview Preview { get; private set; }

    public void Bind(PhonePanel panel, PhonePreview preview)
    {
        Panel = panel;
        Preview = preview;
        OnBind();
    }

    protected virtual void OnBind() { }

    public abstract void Refresh();

    public virtual void ResetDemo() { }

    public virtual void ResetScroll() { }
}
