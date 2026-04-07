using System.IO;
using UnityEngine;
using NetMQ;
using NetMQ.Sockets;
using System;
using NetMQ.Monitoring;
using Google.Protobuf;
using EasyButtons;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.AsyncOperations;
using System.Collections.Generic;
//using UniRx;
using Cysharp.Threading.Tasks;
using Cysharp.Text;
using System.Threading;

public class VoogleClient : MonoBehaviour
{
	#region Private Fields
	//[SerializeField]
	//private bool											debugMatches = false;
	private readonly string									localAddress = "tcp://127.0.0.1";
	private string											vooglePath;
	private string											pythonPath;
	private string											serverScript;
	private string											voogleDataPath;
	private string											voogleAudioPath;
	private string											voogleRepresentationsPath;
	private System.Diagnostics.Process						serverProcess = null;
	private RequestSocket									socket;
	private NetMQMonitor									monitor;
	private NetMQPoller										poller;
	private bool											isUserInitiatedDisconnection = false;
	private int												port;
	private UniTaskCompletionSource<Voogle.proto.Matches>	matchesSource = null;
	private UniTaskCompletionSource							updateSource = null;
	private UniTaskCompletionSource							pingSource = null;
	private UniTaskCompletionSource							connectSource = null;
	private readonly CancellationTokenSource				tokenSource = new();

	#endregion

	#region Properties
	public bool												IsConnected {get; private set;} = false;
	public bool												IsClosed {get; private set;} = true;
	#endregion

	#region Editor
	[Button(Mode = ButtonMode.EnabledInPlayMode)]
	public async void Ping()
	{
		if (IsConnected)
			await PingAsync(10);
		Debug.Log("Pinging has been ended");
	}
	#endregion

	public static void	OnMatchesReceived(Matches matches)
	{
		using Utf16ValueStringBuilder sb = ZString.CreateStringBuilder();
		sb.Append(matches.normalizedDuration);
		sb.Append(' ');
		foreach (Voogle.proto.GroupMatches match in matches.matches.Matches_)
		{
			sb.Append(match.Group);
			sb.Append(" group matches:\n");
			for (int i = 0; i < match.Names.Count; i += 1)
			{
				sb.Append(match.Scores[i]);
				sb.Append(' ');
				sb.AppendLine(match.Names[i]);
			}
		}
		Debug.Log(sb.ToString());
	}

	public async UniTask	PingAsync(ushort times)
	{
		while (IsConnected && times-- > 0)
		{
			while (pingSource != null)
				await pingSource.Task;
			pingSource = new();
			Voogle.proto.RequestHeader	hdr = new() {Type = Voogle.proto.RequestType.Ping};
			socket.SendFrame(hdr.ToByteArray());
			Debug.Log("Ping has been sent. " + times + " left");
			try
			{
				await pingSource.Task.AttachExternalCancellation(tokenSource.Token);
				pingSource = null;
				Debug.Log("Pong has been received");
			}
			catch (OperationCanceledException)
			{
				Debug.LogError("Disconnection had occured when one tried to receive pong");
			}
		}
	}

	public async UniTask	UpdateVoogleAsync()
	{
		if (IsConnected)
		{
			while (updateSource != null)
				await updateSource.Task;
			updateSource = new();
			Voogle.proto.RequestHeader	hdr = new() {Type = Voogle.proto.RequestType.UpdateVoogle};
			socket.SendFrame(hdr.ToByteArray());
			try
			{
				await updateSource.Task.AttachExternalCancellation(tokenSource.Token);
				updateSource = null;
				Debug.Log("Voogle has been updated");
			}
			catch (OperationCanceledException)
			{
				Debug.LogError("Disconnection had occured when one tried to update Voogle");
			}
		}
	}

	public async UniTask<Matches>	GetMatchesAsync(VoiceQuery query)
	{
		Matches	matches = null;
		if (IsConnected)
		{
			while (matchesSource != null)
				await matchesSource.Task;
			matchesSource = new();
			Voogle.proto.RequestHeader	hdr = new() {Type = Voogle.proto.RequestType.VoiceQuery};
			socket.SendMoreFrame(hdr.ToByteArray()).SendFrame(query.query.ToByteArray());
			try
			{
				Voogle.proto.Matches	pmatches = await matchesSource.Task.AttachExternalCancellation(tokenSource.Token);
				matchesSource = null;
				matches = Matches.Create(pmatches, query.normalizedDuration);
			}
			catch (OperationCanceledException)
			{
				Debug.LogError("Disconnection had occured when one tried to get matches");
			}
		}
		else
			Debug.LogWarning("Getting audio clip data has failed");
		return matches;
	}

	public void	StopServer()
	{
		isUserInitiatedDisconnection = true;
		if (serverProcess is not null && !serverProcess.HasExited)
		{
			if (IsConnected)
			{
				Voogle.proto.RequestHeader disconnectHeader
					= new() {Type = Voogle.proto.RequestType.Disconnect};
				socket.SendFrame(disconnectHeader.ToByteArray());
				serverProcess.WaitForExit(10000);
			}
			if (serverProcess is not null && serverProcess.HasExited == false)
			{
				Debug.LogWarning("Voogle process clean exit was failed");
				serverProcess.Kill();
				serverProcess.WaitForExit();
			}
			Debug.Log("Server has been closed");
		}
		if (serverProcess is not null)
		{
			serverProcess.Dispose();
			serverProcess = null;
		}
	}

	public void	CloseSocket()
	{
		if (!poller.IsDisposed)
		{
			monitor.DetachFromPoller();
			poller.Dispose();
			monitor.Dispose();
		}
		if (!socket.IsDisposed)
		{
			socket.Unbind(localAddress + ':' + port);
			socket.Close();
			Debug.Log("Socket closed");
		}
		NetMQConfig.Cleanup();
	}

	private async UniTask<bool>	StartVoogleServer()
	{
		bool	started = false;

		OpenSocket();
		if (!IsClosed && serverProcess is null && StartServerProcess())
		{
			while (connectSource != null)
				await connectSource.Task;
			connectSource = new();
			isUserInitiatedDisconnection = false;
			try
			{
				await connectSource.Task.AttachExternalCancellation(tokenSource.Token);
				connectSource = null;
				started = true;
			}
			catch (OperationCanceledException)
			{
				Debug.LogError("Socket closure had occured when one tried to connect");
			}
		}
		return started;
	}

	private void	OpenSocket()
	{
		const ushort	startUpAttempts = 10;
		ushort			i;

		for (i = 0; IsClosed && i < startUpAttempts; i++)
		{
			try
			{
				socket = new();
				StartPoller();
				port = socket.BindRandomPort(localAddress);
				Debug.Log("Socket has been created on port " + port);
				StartMonitor();
				IsClosed = false;
			}
			catch (AddressAlreadyInUseException)
			{
				Debug.LogWarning("Failed to startup Voogle server on port " + port);
			}
			catch (Exception)
			{
				Debug.LogError("An unhandled exception has been raised when tried to startup"
					+ "Voogle server");
			}
		}
	}

	private void	StartPoller()
	{
		poller = new() {socket};
		socket.ReceiveReady += (s, a) =>
			{
				Voogle.proto.ResponseHeader	repHdr = Voogle.proto.ResponseHeader.Parser
												.ParseFrom(a.Socket.ReceiveFrameBytes());
				switch (repHdr.Response)
				{
					case Voogle.proto.ResponseType.Matches:
						matchesSource.TrySetResult(Voogle.proto.Matches.Parser.ParseFrom(
							a.Socket.ReceiveFrameBytes()));
						break;
					case Voogle.proto.ResponseType.Pong:
						pingSource.TrySetResult();
						break;
					case Voogle.proto.ResponseType.Updated:
						updateSource.TrySetResult();
						break;
					default:
						break;
				}
			};
		poller.RunAsync();
		Debug.Log("Poller has been started");
	}

	private void	StartMonitor()
	{
		monitor =  new NetMQMonitor(socket, "inproc://voogle.inproc", SocketEvents.Accepted
							| SocketEvents.Disconnected);
		monitor.Accepted += (s, a) =>
			{
				IsConnected = true;
				connectSource.TrySetResult();
				Debug.Log(a.Address + " connected");
			};
		monitor.Disconnected += (s, a) =>
			{
				string	msg = a.Address + " disconnected";
				IsConnected = false;
				if (isUserInitiatedDisconnection)
					Debug.Log(msg);
				else
					Debug.LogWarning(msg);
			};
		monitor.AttachToPoller(poller);
		Debug.Log("Monitor has been started");
	}

	private async void	Start()
	{
		vooglePath = Path.Join(Application.streamingAssetsPath, "voogle");
		pythonPath = Path.Join(vooglePath, "voogle_env/Scripts/python.exe");
		serverScript = Path.Join(vooglePath, "voogle_server.py");
		voogleDataPath = Path.Join(Application.persistentDataPath, "voogle");
		voogleAudioPath = Path.Join(voogleDataPath, "audio");
		voogleRepresentationsPath = Path.Join(voogleDataPath, "representations");
		Debug.LogFormat("vooglePath: {0}\npythonPath: {1}\nserverScript: {2}\nvoogleDataPath: {3}\nvoogleAudioPath: {4}\nvoogleRepresentationsPath: {5}", vooglePath, pythonPath, serverScript, voogleDataPath, voogleAudioPath, voogleRepresentationsPath);
		Directory.CreateDirectory(voogleDataPath);
		Directory.CreateDirectory(voogleRepresentationsPath);
		await RestoreAudio();
		AsyncIO.ForceDotNet.Force();
		if (await StartVoogleServer())
		{
			await UniTask.SwitchToMainThread();
			//CountingMessageBroker.Subscribe<VoiceQuery>(async v =>
			//	{
			//		Matches	matches = await GetMatchesAsync(v);
			//		if (matches is not null)
			//			CountingMessageBroker.Publish(matches);
			//	}).AddTo(this);
			//if (debugMatches)
			//	CountingMessageBroker.Subscribe<Matches>(m => OnMatchesReceived(m)).AddTo(this);
		}
	}

	private async UniTask	RestoreAudio()
	{
		AsyncOperationHandle<IList<IResourceLocation>>	locationHandler = Addressables
			.LoadResourceLocationsAsync("Audio");
		List<AsyncOperationHandle<AudioClip>>	clipHandlers = new();
		await locationHandler.Task.AsUniTask();
		if (locationHandler.Status == AsyncOperationStatus.Succeeded)
		{
			foreach (IResourceLocation location in locationHandler.Result)
			{
				string	name = Path.ChangeExtension(Path.GetFileName(location.PrimaryKey), "wav");
				string	path = Path.Join(voogleAudioPath, Enum.GetName(typeof(Voogle.proto.VoogleGroup), 1).ToLower(), name);
				if (!File.Exists(path))
				{
					AsyncOperationHandle<AudioClip>	clipHandler = Addressables
						.LoadAssetAsync<AudioClip>(location);
					clipHandler.Completed += clip => SavWav.Save(path, clip.Result, true);
					clipHandlers.Add(clipHandler);
				}
			}
			foreach (AsyncOperationHandle<AudioClip> clipHandler in clipHandlers)
			{
				await clipHandler.Task.AsUniTask();
				if (clipHandler.Status == AsyncOperationStatus.Failed)
					Debug.LogErrorFormat("Failed to load {0}", clipHandler.Result.name);
				clipHandler.Release();
			}
			locationHandler.Release();
		}
		else
			Debug.LogError("Failed to load standard audio clips");
	}

	private bool	StartServerProcess()
	{
		using Utf16ValueStringBuilder	b = ZString.CreateStringBuilder();
		b.AppendFormat("\"{0}\" {1} \"{2}\" \"{3}\" \"{4}\"", serverScript, port, vooglePath,
			voogleRepresentationsPath, voogleAudioPath);
		foreach (int group in Enum.GetValues(typeof(Voogle.proto.VoogleGroup)))
		{
			if (group > 0)
				b.AppendFormat(" {0}", group);
		}
		System.Diagnostics.ProcessStartInfo	pinfo = new()
			{
				FileName = pythonPath,
				Arguments = b.ToString(),
				UseShellExecute = false,
				RedirectStandardInput = true,
				RedirectStandardError = true,
				RedirectStandardOutput = true,
				WorkingDirectory = vooglePath,
			};
		serverProcess = new()
			{
				StartInfo = pinfo,
				EnableRaisingEvents = true
			};
		serverProcess.OutputDataReceived += (o, a) =>
			{
				if (!string.IsNullOrEmpty(a.Data))
					Debug.LogFormat("Voogle Server: {0}", a.Data);
			};
		serverProcess.ErrorDataReceived += (o, a) =>
			{
				if (!string.IsNullOrEmpty(a.Data))
					Debug.LogErrorFormat("Voogle Server: {0}", a.Data);
			};
		serverProcess.Exited += new EventHandler(async (s, e) => 
				{
					string log = "Server exited";
					//CancelAllAwaitables();
					IsClosed = true;
					if (serverProcess is not null)
					{
						serverProcess.Dispose();
						serverProcess = null;
						CloseSocket();
						if (isUserInitiatedDisconnection)
							Debug.Log(log);
						else
						{
							Debug.LogWarning(log);
							await StartVoogleServer();
						}
					}
				});
		serverProcess.Start();
		serverProcess.BeginErrorReadLine();
		serverProcess.BeginOutputReadLine();
		if (serverProcess.HasExited)
			Debug.LogError("Can't start a process");
		else
			Debug.Log("Voogle process has been started");
		return !serverProcess.HasExited;
	}

	private void	OnDestroy()
	{
		tokenSource.Cancel();
		StopServer();
		CloseSocket();
	}
}
