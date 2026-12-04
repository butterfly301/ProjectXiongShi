using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class PhoneChatComposer : MonoBehaviour
{
    [SerializeField] private TMP_InputField _input;
    [SerializeField] private RectTransform _content;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private PhoneChatBubble _outgoing;
    [SerializeField] private UnityEvent<string> _messageSent = new UnityEvent<string>();

    private readonly List<PhoneChatBubble> _messages = new List<PhoneChatBubble>();

    public UnityEvent<string> MessageSent => _messageSent;

    public void Send()
    {
        Send(_input.text);
    }

    public void Send(string text)
    {
        string message = text.Trim();
        if(message.Length == 0) return;

        PhoneChatBubble bubble = Instantiate(_outgoing, _content);
        bubble.SetText(message);
        bubble.gameObject.SetActive(true);
        _messages.Add(bubble);
        _input.SetTextWithoutNotify("");
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
        _scroll.verticalNormalizedPosition = 0f;
        _input.ActivateInputField();
        _messageSent.Invoke(message);
    }

    public void ResetMessages()
    {
        foreach(PhoneChatBubble message in _messages)
        {
            message.gameObject.SetActive(false);
            Destroy(message.gameObject);
        }
        _messages.Clear();
        _input.SetTextWithoutNotify("");
        _input.DeactivateInputField();
        _scroll.verticalNormalizedPosition = 1f;
    }
}
