using System.Collections.Generic;

public sealed class ClassmateChat
{
    public string Id { get; }
    public string Name { get; }
    public string SpriteName { get; }
    private readonly List<ClassmateChatLine> _messages;
    public IReadOnlyList<ClassmateChatLine> Messages => _messages;

    public string ShowText => Messages.Count == 0 ? string.Empty : Messages[Messages.Count - 1].Context;

    public ClassmateChat(string id, string name, string spriteName, IReadOnlyList<ClassmateChatLine> messages)
    {
        Id = id;
        Name = name;
        SpriteName = spriteName;
        _messages = new List<ClassmateChatLine>(messages);
    }

    internal void AddMessage(ClassmateChatLine message) => _messages.Add(message);
}
