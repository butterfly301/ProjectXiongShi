using TMPro;
using UnityEngine;

public sealed class PhoneChatBubble : MonoBehaviour
{
    [SerializeField] private TMP_Text _text;

    public void SetText(string text)
    {
        _text.richText = false;
        _text.text = text;
    }
}
