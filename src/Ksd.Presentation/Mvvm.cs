using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Ksd.Presentation
{
    /// <summary>Minimal INotifyPropertyChanged base (no UI framework dependency).</summary>
    public abstract class ObservableObject : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void Raise([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value; Raise(name); return true;
        }
    }

    public sealed class RelayCommand : ICommand
    {
        private readonly Action<object?> _run; private readonly Func<object?, bool>? _can;
        public RelayCommand(Action<object?> run, Func<object?, bool>? can = null) { _run = run; _can = can; }
        public RelayCommand(Action run, Func<bool>? can = null) : this(_ => run(), can == null ? null : new Func<object?, bool>(_ => can())) { }
        public event EventHandler? CanExecuteChanged;
        public bool CanExecute(object? parameter) => _can?.Invoke(parameter) ?? true;
        public void Execute(object? parameter) { if (CanExecute(parameter)) _run(parameter); }
        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Asynchronous, cancellable command. The work runs off the UI thread (Task.Run inside the workspace); <see cref="Cancel"/> requests
    /// cooperative cancellation. Errors are captured into <see cref="LastError"/> instead of crashing the UI.
    /// </summary>
    public sealed class AsyncCommand : ObservableObject, ICommand
    {
        private readonly Func<CancellationToken, Task> _run; private readonly Func<bool>? _can;
        private CancellationTokenSource? _cts; private bool _busy; private string? _error;
        public AsyncCommand(Func<CancellationToken, Task> run, Func<bool>? can = null) { _run = run; _can = can; }
        public bool IsBusy { get => _busy; private set { if (Set(ref _busy, value)) CanExecuteChanged?.Invoke(this, EventArgs.Empty); } }
        public string? LastError { get => _error; private set => Set(ref _error, value); }
        public event EventHandler? CanExecuteChanged;
        public bool CanExecute(object? parameter) => !IsBusy && (_can?.Invoke() ?? true);
        public async void Execute(object? parameter) => await ExecuteAsync();
        public async Task ExecuteAsync()
        {
            if (!CanExecute(null)) return;
            _cts = new CancellationTokenSource(); IsBusy = true; LastError = null;
            try { await _run(_cts.Token).ConfigureAwait(true); }
            catch (OperationCanceledException) { LastError = "Cancelled by the user."; }
            catch (Exception e) when (e is InvalidOperationException || e is ArgumentException || e is ArithmeticException || e is System.IO.IOException || e is FormatException || e is KeyNotFoundException || e is System.Text.Json.JsonException)
            { LastError = e.Message; }
            finally { IsBusy = false; _cts.Dispose(); _cts = null; }
        }
        public void Cancel() => _cts?.Cancel();
        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
