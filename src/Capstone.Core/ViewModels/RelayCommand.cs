using System.Windows.Input;

namespace Capstone.Core.ViewModels;

/// <summary>
/// A button, as an object: "can I run?" and "run", plus an event that tells the button to ask again.
/// ICommand lives in System.ObjectModel, not in any UI framework, so Core stays free of Avalonia.
/// </summary>
public sealed class RelayCommand : ICommand
{
    private readonly Action<object?> _run;
    private readonly Func<object?, bool>? _canRun;

    public RelayCommand(Action<object?> run, Func<object?, bool>? canRun = null)
    {
        ArgumentNullException.ThrowIfNull(run);
        _run = run;
        _canRun = canRun;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canRun?.Invoke(parameter) ?? true;

    // Bindings aren't careful: a click can arrive when CanExecute said no. Do nothing, quietly.
    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
            _run(parameter);
    }

    /// <summary>The button only re-asks CanExecute when it is told to. Call this when the answer may have changed.</summary>
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}