using System;
using UnityEngine;

[Serializable]
public sealed class PhoneDemoOrder
{
    public string id;
    public string name;
    public string person;
    public string note;
    public float rate;
    public string status;
    [NonSerialized] public int queue;
}
