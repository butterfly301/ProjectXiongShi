using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenuChatRow : MonoBehaviour, IPool
{
    [SerializeField] private GameObject _heading;
    [SerializeField] private TMP_Text _headingLabel;
    [SerializeField] private GameObject _message;
    [SerializeField] private Image _groupIcon;
    [SerializeField] private Image _avatar;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _preview;
    [SerializeField] private Button _open;

    private Action<int> _onOpen;
    private int _index;

    public void BindHeading(string title)
    {
        _open.interactable = false;
        _message.SetActive(false);
        _headingLabel.text = title;
        _heading.SetActive(true);
    }

    public void Bind(GroupChat group, Sprite icon)
    {
        _groupIcon.sprite = icon;
        ShowMessage(group.Name, group.ShowText, showAvatar: false);
    }

    public void Bind(ClassmateChat chat, Sprite avatar)
    {
        _avatar.sprite = avatar;
        ShowMessage(chat.Name, chat.ShowText, showAvatar: true);
    }

    public void SetOpen(int index, Action<int> onOpen)
    {
        _index = index;
        _onOpen = onOpen;
        _open.interactable = true;
    }

    private void ShowMessage(string name, string preview, bool showAvatar)
    {
        _heading.SetActive(false);
        _groupIcon.gameObject.SetActive(!showAvatar);
        _avatar.gameObject.SetActive(showAvatar);
        _name.text = name;
        _preview.text = preview;
        _message.SetActive(true);
    }

    private void Open() => _onOpen(_index);

    void IPool.OnPoolInit() => _open.onClick.AddListener(Open);
    void IPool.OnPoolGet() { }
    void IPool.OnPoolReturn() => _onOpen = null;
    void IPool.OnPoolDestroy() => _open.onClick.RemoveListener(Open);
}
