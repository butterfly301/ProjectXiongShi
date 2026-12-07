using UnityEngine;
using UnityEngine.UI;

public class MessageboardLink : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private string _url = "https://fairyonthetree.cn/messageboard/";

    private void Awake() => _button.onClick.AddListener(Open);

    private void Open() => Application.OpenURL(_url);
}
