using TMPro;
using UnityEngine;

public sealed class PhonePreviewOrderRow : MonoBehaviour
{
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _status;
    [SerializeField] private TMP_Text _price;
    [SerializeField] private TMP_Text _note;
    [SerializeField] private UnityEngine.UI.Image _avatar;

    public void SetOrder(string name, string status, string price, string note, Sprite avatar)
    {
        _name.text = name;
        _status.text = status;
        _price.text = price;
        _note.text = note;
        _avatar.sprite = avatar;
    }
}
