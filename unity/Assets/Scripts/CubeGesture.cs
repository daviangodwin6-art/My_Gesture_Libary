using UnityEngine;

public class CubeGesture : MonoBehaviour
{
    [Header("Material (drag from Project panel)")]
    public Material cubeMaterial;

    [Header("Effects")]
    public ParticleSystem starPop;   // drag your StarPop particle system here

    [Header("Colours")]
    public Color fistColor = Color.red;
    public Color palmColor = Color.green;
    public Color defaultColor = Color.white;

    [Tooltip("Gesture must be held this long before it fires")]
    public float holdTime = 0.1f;

    Material mat;          // the cube's own copy of the material
    string current = "None";
    float since;
    bool fired;

    void Start()
    {
        var rend = GetComponent<Renderer>();
        if (cubeMaterial != null)
            rend.sharedMaterial = cubeMaterial;   // apply your material

        mat = rend.material;                      // make ONE copy for this cube
        SetColor(defaultColor);
    }

    void Update()
    {
        var m = GestureReceiver.Latest;
        string g = m.hand ? m.gesture : "None";

        if (g != current)
        {
            current = g;
            since = Time.time;
            fired = false;
            return;
        }

        if (!fired && Time.time - since >= holdTime)
        {
            fired = true;
            OnGesture(g);
        }
    }

    void OnGesture(string g)
    {
        switch (g)
        {
            case "Closed_Fist": SetColor(fistColor); break;
            case "Open_Palm": SetColor(palmColor); break;
            case "Victory": PlayStarPop(); break;
        }
        Debug.Log($"Fired: {g}");
    }

    void SetColor(Color c)
    {
        // URP / Shader Graph use _BaseColor; Built-in uses _Color
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        else if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
        else Debug.LogWarning($"Material '{mat.name}' has no colour property");
    }
    void PlayStarPop()
    {
        if (starPop == null) return;
        starPop.transform.position = transform.position;  // burst at the cube
        starPop.Play();
    }
}