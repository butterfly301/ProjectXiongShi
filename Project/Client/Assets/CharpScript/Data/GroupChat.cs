// 群聊的基类，主要是展示所需的一些数据
using System.Collections.Generic;

public class GroupChat
{
    public string Name;

    public string SpriteName;

    private readonly List<GroupChatLine> _messages = new List<GroupChatLine>();

    public IReadOnlyList<GroupChatLine> Messages => _messages;

    public string ShowText => Messages.Count == 0 ? string.Empty : Messages[Messages.Count - 1].Context;

    protected List<GroupMember> members;

    internal void AddMessage(GroupChatLine message) => _messages.Add(message);
}
