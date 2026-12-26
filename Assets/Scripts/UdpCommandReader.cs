using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public class UdpCommandReader : MonoBehaviour
{
	[SerializeField]
	private int port = 11000;

	private UdpClient udpClient;
	private StreamerBotListener listener;
	// Written by the UDP thread, shown on screen by Update (UI can only be changed on the main thread).
	private volatile string lastUdpText;
	private volatile string statusText;

	void Start()
	{
		listener = GetComponent<StreamerBotListener>();
		if (listener == null)
			listener = StreamerBotListener.Instance;
		if (listener == null)
		{
			Debug.LogError("[UdpCommandReader] Add StreamerBotListener on the same GameObject.");
			return;
		}

		try
		{
			udpClient = new UdpClient(port);
			udpClient.BeginReceive(OnReceive, null);
			statusText = $"[UdpCommandReader] Listening on UDP port {port}.";
			Debug.Log(statusText);
		}
		catch (SocketException e)
		{
			statusText = $"[UdpCommandReader] Could not bind port {port}: {e.Message}. Another app may be using it.";
			Debug.LogError(statusText);
		}
	}

	void Update()
	{
		if (listener == null)
			return;

		string status = statusText;
		if (status != null)
		{
			statusText = null;
			listener.SetStatus(status);
		}

		string udpText = lastUdpText;
		if (udpText != null)
		{
			lastUdpText = null;
			listener.SetLastMessage(udpText);
		}
	}

	private void OnReceive(IAsyncResult res)
	{
		if (udpClient == null)
			return;

		try
		{
			IPEndPoint remoteIp = new IPEndPoint(IPAddress.Any, port);
			byte[] receivedBytes = udpClient.EndReceive(res, ref remoteIp);
			string message = Encoding.UTF8.GetString(receivedBytes);
			// This runs on a background thread: no Unity objects may be touched here.
			if (listener != null)
				listener.ReceiveChat(message, "");
			lastUdpText = $"[UdpCommandReader] UDP from {remoteIp}: {message}";
			Debug.Log(lastUdpText);
		}
		catch (ObjectDisposedException)
		{
			return;
		}
		catch (Exception e)
		{
			Debug.LogWarning($"[UdpCommandReader] Receive error: {e.Message}");
		}

		try
		{
			udpClient.BeginReceive(OnReceive, null);
		}
		catch (ObjectDisposedException) { }
	}

	void OnDestroy()
	{
		udpClient?.Close();
		udpClient = null;
	}
}
