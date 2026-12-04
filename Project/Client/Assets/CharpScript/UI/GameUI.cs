using UnityEngine;

public class GameUI : MonoBehaviour
{
    [SerializeField] private VirtualList _phoneList;

    private GameState _state;

    private void OnEnable()
    {
        _state = GameState.Instance;
        _state.PhoneListChanged += RefreshPhoneList;
        _state.PhoneProgressChanged += _phoneList.RefreshVisible;
        RefreshPhoneList();
    }

    private void OnDisable()
    {
        _state.PhoneListChanged -= RefreshPhoneList;
        _state.PhoneProgressChanged -= _phoneList.RefreshVisible;
        _phoneList.ClearBinding();
    }

    private void RefreshPhoneList() => _phoneList.SetData(AddressableKeys.Phone_Prefab, _state.PhoneCount, BindPhone);

    private void BindPhone(RectTransform item, int index)
    {
        var (meters, targetMeters) = _state.GetPhoneProgress(index);
        item.GetComponent<Phone>().SetProgress(meters, targetMeters);
    }
}
