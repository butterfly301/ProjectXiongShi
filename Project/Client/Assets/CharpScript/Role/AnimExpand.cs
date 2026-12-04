using System;
using System.Collections.Generic;
using UnityEngine;

public class AnimExpand : MonoBehaviour
{
    [SerializeField] private Animator _anim;

    private readonly Dictionary<string, Action> _actionDic = new Dictionary<string, Action>();

    /// <summary>Animator：外部不需要赋值，为空时自动从本物体取。</summary>
    public Animator Anim => _anim != null ? _anim : (_anim = GetComponent<Animator>());

    /// <summary>注册键名对应的处理；同一键名只保留第一次注册的结果。</summary>
    public void Register(string name, Action action)
    {
        _actionDic.TryAdd(name, action);
    }

    /// <summary>触发键名对应的处理。关键帧事件不带数值，回调只表示"这个时机到了"。</summary>
    public void Trigger(string name)
    {
        if(_actionDic.TryGetValue(name, out var action))
        {
            action?.Invoke();
        }
    }

    /// <summary>关键帧事件入口：动画窗口里方法选它，String 参数填键名。</summary>
    public void OnAnimEvent(string name)
    {
        Trigger(name);
    }

    #region Animator 参数与状态

    public void SetTrigger(string name)
    {
        if(Anim == null || string.IsNullOrEmpty(name))
            return;

        Anim.SetTrigger(name);
    }

    public void SetBool(string name, bool value)
    {
        if(Anim == null || string.IsNullOrEmpty(name))
            return;

        Anim.SetBool(name, value);
    }

    public void SetFloat(string name, float value)
    {
        if(Anim == null || string.IsNullOrEmpty(name))
            return;

        Anim.SetFloat(name, value);
    }

    public void SetInteger(string name, int value)
    {
        if(Anim == null || string.IsNullOrEmpty(name))
            return;

        Anim.SetInteger(name, value);
    }

    /// <summary>当前是否处于指定状态。过渡期返回 false：那时 GetCurrentAnimatorStateInfo 读到的还是源状态。</summary>
    public bool IsState(string stateName, int layer = 0)
    {
        if(Anim == null || string.IsNullOrEmpty(stateName))
            return false;

        if(Anim.IsInTransition(layer))
            return false;

        return Anim.GetCurrentAnimatorStateInfo(layer).IsName(stateName);
    }

    #endregion
}
