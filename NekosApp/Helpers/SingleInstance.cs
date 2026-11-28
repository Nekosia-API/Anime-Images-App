using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using AnimeImages.Core;

namespace AnimeImages.Helpers;

// Named events exist only on Windows, so other systems use a lock file and a named pipe
internal sealed partial class SingleInstance : IDisposable
{
	private const int AnyProcess = -1;
	private readonly EventWaitHandle? _activation;
	private readonly Lock _activationLock = new();
	private readonly CancellationTokenSource _listening = new();
	private readonly FileStream? _lock;
	private readonly NamedPipeServerStream? _pipe;
	private Action? _activate;
	private bool _activationPending;
	private RegisteredWaitHandle? _registration;

	private SingleInstance(EventWaitHandle activation)
	{
		_activation = activation;
	}

	private SingleInstance(FileStream fileLock, NamedPipeServerStream pipe)
	{
		_lock = fileLock;
		_pipe = pipe;
		// Listening starts right away, so a second instance never connects to an idle pipe
		_ = ListenAsync(pipe, _listening.Token);
	}

	public void Dispose()
	{
		_registration?.Unregister(null);
		_activation?.Dispose();
		_listening.Cancel();
		_pipe?.Dispose();
		_lock?.Dispose();
		_listening.Dispose();
	}

	internal static SingleInstance? TryAcquire(string name)
	{
		if (!OperatingSystem.IsWindows()) return TryAcquirePortable(name);

		var activation = new EventWaitHandle(false, EventResetMode.AutoReset, name, out bool isFirst);
		if (isFirst) return new SingleInstance(activation);

		using (activation)
		{
			AllowSetForegroundWindow(AnyProcess);
			activation.Set();
		}

		return null;
	}

	internal static SingleInstance? TryAcquirePortable(string name)
	{
		byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{name}|{Environment.UserName}"));
		string id = "nekosia-" + Convert.ToHexString(hash.AsSpan(0, 8));
		Directory.CreateDirectory(Program.AppData);
		FileStream fileLock;
		try
		{
			fileLock = new FileStream(Path.Combine(Program.AppData, id + ".lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
		}
		catch (IOException)
		{
			SignalRunningInstance(id);
			return null;
		}

		return new SingleInstance(fileLock, new NamedPipeServerStream(id, PipeDirection.In, 1, PipeTransmissionMode.Byte,
			PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly));
	}

	internal void OnActivationRequested(Action activate)
	{
		if (_activation != null)
		{
			_registration?.Unregister(null);
			_registration = ThreadPool.RegisterWaitForSingleObject(_activation, (_, _) => activate(), null, Timeout.Infinite, false);
			return;
		}

		lock (_activationLock)
		{
			_activate = activate;
			if (!_activationPending) return;
			_activationPending = false;
		}

		activate();
	}

	private async Task ListenAsync(NamedPipeServerStream pipe, CancellationToken cancellationToken)
	{
		try
		{
			while (!cancellationToken.IsCancellationRequested)
			{
				await pipe.WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);
				Activate();
				await WaitForClientToLeaveAsync(pipe, cancellationToken).ConfigureAwait(false);
				pipe.Disconnect();
			}
		}
		catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException)
		{
		}
		catch (IOException ex)
		{
			Program.Logger?.Warn(ex, "Single instance listener stopped");
		}
	}

	private void Activate()
	{
		Action? activate;
		lock (_activationLock)
		{
			activate = _activate;
			_activationPending = activate == null;
		}

		activate?.Invoke();
	}

	// Disconnecting earlier breaks the client while it is still verifying the owner of the pipe
	private static async Task WaitForClientToLeaveAsync(NamedPipeServerStream pipe, CancellationToken cancellationToken)
	{
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		timeout.CancelAfter(TimeSpan.FromSeconds(5));
		try
		{
			await pipe.ReadAtLeastAsync(new byte[1], 1, false, timeout.Token).ConfigureAwait(false);
		}
		catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
		{
		}
	}

	private static void SignalRunningInstance(string id)
	{
		try
		{
			using var client = new NamedPipeClientStream(".", id, PipeDirection.Out, PipeOptions.CurrentUserOnly);
			client.Connect(2000);
		}
		// InvalidOperationException: the running instance closed the pipe while shutting down
		catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException or InvalidOperationException)
		{
		}
	}

	[LibraryImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool AllowSetForegroundWindow(int processId);
}
