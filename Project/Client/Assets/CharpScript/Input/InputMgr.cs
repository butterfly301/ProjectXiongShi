using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class InputMgr : BaseInstance<InputMgr>
{
    private const string AssetKey = "Assets/GameRes/Input/Player.inputactions";

    private readonly Dictionary<string, InputAction> _actions = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(InputAction Action, InputActionPhase Phase), Action<InputAction.CallbackContext>> _listeners = new();
    private InputActionAsset _asset;
    private bool _destroying;

    public bool IsLoaded { get; private set; }
    public bool IsEnabled => IsLoaded && _asset.enabled;

    protected override void Init()
    {
        try
        {
            _asset = ResMgr.Instance.LoadAssetSynchronously<InputActionAsset>(AssetKey);
            IsLoaded = true;

            foreach(var map in _asset.actionMaps)
            {
                map.actionTriggered += OnActionTriggered;
            }

            Enable();
        }
        catch
        {
            Destroy();
            throw;
        }
    }

    public void Enable()
    {
        if(_destroying)
            throw new InvalidOperationException("输入管理器正在销毁。");

        _asset.Enable();
    }

    public void Disable()
    {
        // 保留 canceled 回调，让调用方结束持续输入。
        _asset.Disable();
    }

    public void Register(string actionName, Action<InputAction.CallbackContext> callback, InputActionPhase phase = InputActionPhase.Performed)
    {
        var key = (GetAction(actionName), phase);

        if(_listeners.TryGetValue(key, out var listeners))
            _listeners[key] = listeners + callback;
        else
            _listeners.Add(key, callback);
    }

    public void Unregister(string actionName, Action<InputAction.CallbackContext> callback, InputActionPhase phase = InputActionPhase.Performed)
    {
        var key = (GetAction(actionName), phase);

        if(!_listeners.TryGetValue(key, out var listeners))
            return;

        listeners -= callback;

        if(listeners == null)
            _listeners.Remove(key);
        else
            _listeners[key] = listeners;
    }

    public TValue ReadValue<TValue>(string actionName) where TValue : struct
    {
        return GetAction(actionName).ReadValue<TValue>();
    }

    private InputAction GetAction(string actionName)
    {
        if(_actions.TryGetValue(actionName, out var action))
            return action;

        action = _asset.FindAction(actionName, true);
        _actions.Add(actionName, action);
        return action;
    }

    private void OnActionTriggered(InputAction.CallbackContext context)
    {
        if(_listeners.TryGetValue((context.action, context.phase), out var listeners))
            listeners.Invoke(context);
    }

    public void Clear()
    {
        _listeners.Clear();
        _actions.Clear();
    }

    public override void Destroy()
    {
        if(_destroying)
            return;

        _destroying = true;

        try
        {
            if(IsLoaded)
            {
                try
                {
                    Disable();
                }
                finally
                {
                    foreach(var map in _asset.actionMaps)
                    {
                        map.actionTriggered -= OnActionTriggered;
                    }

                    ResMgr.Instance.Release<InputActionAsset>(AssetKey);
                    _asset = null;
                    IsLoaded = false;
                }
            }
        }
        finally
        {
            Clear();
            base.Destroy();
        }
    }
}
