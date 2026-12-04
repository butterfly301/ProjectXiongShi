using UnityEngine;
using UnityEngine.UI;

public sealed class PhoneComposerView : PhonePageView
{
    [SerializeField] private PhoneChatComposer _composer;
    [SerializeField] private ScrollRect _scroll;

    public override void Refresh() { }

    public override void ResetDemo()
    {
        _composer.ResetMessages();
    }

    public override void ResetScroll()
    {
        _scroll.verticalNormalizedPosition = 1f;
    }
}
