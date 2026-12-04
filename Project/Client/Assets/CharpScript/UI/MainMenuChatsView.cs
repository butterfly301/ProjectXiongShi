using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed class MainMenuChatsView : MonoBehaviour
{
    [SerializeField] private VirtualList _list;
    [SerializeField] private CanvasGroup _listCanvas;
    [SerializeField] private Sprite[] _chatSprites;
    [SerializeField] private MainMenuChatDetail _detail;

    private DataMgr _data;
    private Dictionary<string, Sprite> _spritesByName;
    private Action<int> _openChat;

    private void Awake()
    {
        _spritesByName = _chatSprites.ToDictionary(sprite => sprite.name);
        _openChat = OpenChat;
    }

    private void OnEnable()
    {
        _data = GameMgr.Instance.dataMgr;
        _detail.BackRequested += CloseChat;
        _list.SetData(AddressableKeys.MainMenuChatRow_Prefab, _data.GroupChats.Count + _data.ClassmateChats.Count + 2, BindRow);
    }

    private void OnDisable()
    {
        _detail.BackRequested -= CloseChat;
        CloseChat();
        _list.ClearBinding();
    }

    private void BindRow(RectTransform item, int index)
    {
        MainMenuChatRow row = item.GetComponent<MainMenuChatRow>();
        int classmateHeading = _data.GroupChats.Count + 1;
        if(index == 0)
        {
            row.BindHeading("群聊消息");
        }
        else if(index < classmateHeading)
        {
            GroupChat group = _data.GroupChats[index - 1];
            row.Bind(group, _spritesByName[group.SpriteName]);
            row.SetOpen(index, _openChat);
        }
        else if(index == classmateHeading)
        {
            row.BindHeading("同学消息");
        }
        else
        {
            ClassmateChat chat = _data.ClassmateChats[index - classmateHeading - 1];
            row.Bind(chat, _spritesByName[chat.SpriteName]);
            row.SetOpen(index, _openChat);
        }
    }

    private void OpenChat(int index)
    {
        _list.StopMovement();
        int classmateHeading = _data.GroupChats.Count + 1;
        if(index < classmateHeading)
        {
            GroupChat group = _data.GroupChats[index - 1];
            _detail.Show(group.Name, group.Messages, _spritesByName, text => _data.Send(group, text), showSender: true,
                orders: group is RunOrderGroup ? _data.Orders : null, purchase: _data.TryPurchaseProduct);
        }
        else
        {
            ClassmateChat chat = _data.ClassmateChats[index - classmateHeading - 1];
            _detail.Show(chat.Name, chat.Messages, _spritesByName, text => _data.Send(chat, text), showSender: false);
        }
        _listCanvas.interactable = false;
        _listCanvas.blocksRaycasts = false;
    }

    private void CloseChat()
    {
        _detail.Close();
        _listCanvas.interactable = true;
        _listCanvas.blocksRaycasts = true;
        _list.RefreshVisible();
    }
}
