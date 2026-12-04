using UnityEngine;

public sealed class PhoneConversationView : PhonePageView
{
    [SerializeField] private string _contact;
    [SerializeField] private PhoneChatComposer _composer;

    protected override void OnBind()
    {
        _composer.MessageSent.AddListener(HandleMessage);
    }

    public override void Refresh() { }

    public override void ResetDemo()
    {
        _composer.ResetMessages();
    }

    private void HandleMessage(string text)
    {
        Preview.SetConversationMessage(_contact, text);
    }
}
