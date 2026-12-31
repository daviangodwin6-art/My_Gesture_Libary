using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

// Shows the camera picture that gesture_server.py sends as JPEGs. Sits on a RawImage.
// Unity can't open the camera itself, because Python is already using it.
[RequireComponent(typeof(RawImage), typeof(AspectRatioFitter))]
public class CameraFeed : MonoBehaviour
{
    public int port = 5053;

    UdpClient client;
    Thread thread;
    volatile bool running;
    volatile byte[] newest;         // waiting to be shown, null = nothing new
    Texture2D texture;

    void OnEnable()
    {
        client = new UdpClient(new IPEndPoint(IPAddress.Loopback, port));   // this PC only
        client.Client.ReceiveBufferSize = 1 << 20;      // room for several pictures, or Windows drops some
        running = true;
        thread = new Thread(ReceiveLoop) { IsBackground = true };
        thread.Start();
    }

    // Runs on a background thread: ONLY store. No Unity API calls here.
    void ReceiveLoop()
    {
        var ep = new IPEndPoint(IPAddress.Any, 0);
        while (running)
        {
            try { newest = client.Receive(ref ep); }    // a late picture is replaced, never queued
            catch (SocketException) { /* socket closed when stopping */ }
            catch (System.ObjectDisposedException) { }
        }
    }

    void Update()
    {
        byte[] jpg = newest;
        if (jpg == null) return;
        newest = null;

        if (texture == null) texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
        if (!texture.LoadImage(jpg)) return;            // LoadImage also sets the texture's size

        var image = GetComponent<RawImage>();
        image.texture = texture;
        image.color = Color.white;                      // black in the scene until the first picture
        GetComponent<AspectRatioFitter>().aspectRatio = (float)texture.width / texture.height;
    }

    void OnDisable()
    {
        running = false;
        client?.Close();            // frees the port so the next Play works
    }

    void OnDestroy() { Destroy(texture); }
}
