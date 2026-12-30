using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

// Must match the JSON keys Python sends: gesture, x, y, hand
[System.Serializable]
public class GestureMsg
{
    public string gesture = "None";
    public float x = 0.5f;
    public float y = 0.5f;
    public bool hand = false;
}

public class GestureReceiver : MonoBehaviour
{
    public int port = 5052;

    // Latest message, readable from any script: GestureReceiver.Latest
    public static GestureMsg Latest = new GestureMsg();
    public static float LastReceiveTime;   // to detect if Python stopped

    UdpClient client;
    Thread thread;
    volatile bool running;
    string lastLogged = "";

    void OnEnable()
    {
        Application.runInBackground = true;   // keep running when Python window has focus
        client = new UdpClient(port);
        running = true;
        thread = new Thread(ReceiveLoop) { IsBackground = true };
        thread.Start();
        Debug.Log($"GestureReceiver listening on UDP {port}");
    }

    // Runs on a background thread: ONLY parse and store. No Unity API calls here.
    void ReceiveLoop()
    {
        var ep = new IPEndPoint(IPAddress.Any, 0);
        while (running)
        {
            try
            {
                byte[] data = client.Receive(ref ep);
                string json = Encoding.UTF8.GetString(data);
                Latest = JsonUtility.FromJson<GestureMsg>(json);
                LastReceiveTime = 0;   // flag: fresh data (time set on main thread)
            }
            catch (SocketException) { /* socket closed when stopping */ }
            catch (System.Exception e) { Debug.LogWarning("Bad packet: " + e.Message); }
        }
    }

    void Update()
    {
        if (LastReceiveTime == 0) LastReceiveTime = Time.time;

        // Log only when the gesture changes, so the Console isn't flooded
        if (Latest.gesture != lastLogged)
        {
            lastLogged = Latest.gesture;
            Debug.Log($"Gesture: {Latest.gesture}  hand: {Latest.hand}  tip: ({Latest.x:F2}, {Latest.y:F2})");
        }
    }

    void OnDisable()
    {
        running = false;
        client?.Close();   // frees the port so the next Play works
    }
}