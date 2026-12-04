using System;
using System.Collections.Generic;

public class StateMechine
{
    private readonly Dictionary<Type, IState> _states = new();
    private IState _currentState;

    public IState CurrentState => _currentState;

    public void AddState(IState state)
    {
        _states.Add(state.GetType(), state);
    }

    public void Init<T>() where T : IState
    {
        _currentState = _states[typeof(T)];
        _currentState.OnEnter();
    }

    public void Update()
    {
        _currentState.OnUpdate();
    }

    public void ChangeState(IState nextState)
    {
        if(object.ReferenceEquals(_currentState, nextState))
            return;

        _currentState.OnExit();
        _currentState = nextState;
        _currentState.OnEnter();
    }

    public void ChangeState<T>() where T : IState
    {
        ChangeState(_states[typeof(T)]);
    }
}
