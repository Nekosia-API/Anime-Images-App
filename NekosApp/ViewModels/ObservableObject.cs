using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace AnimeImages.ViewModels;

public abstract class ObservableObject : INotifyPropertyChanged
{
	public event PropertyChangedEventHandler? PropertyChanged;

	protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
	{
		if (EqualityComparer<T>.Default.Equals(field, value)) return false;
		field = value;
		Raise(name);
		return true;
	}

	protected void Raise([CallerMemberName] string? name = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}
}

public sealed class AsyncCommand(Func<object?, Task> execute, Action<Exception> onError) : ICommand
{
	private bool _running;
	public event EventHandler? CanExecuteChanged;

	public bool CanExecute(object? parameter)
	{
		return !_running;
	}

	public async void Execute(object? parameter)
	{
		if (_running) return;
		_running = true;
		CanExecuteChanged?.Invoke(this, EventArgs.Empty);
		try
		{
			await execute(parameter);
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex)
		{
			onError(ex);
		}
		finally
		{
			_running = false;
			CanExecuteChanged?.Invoke(this, EventArgs.Empty);
		}
	}
}
