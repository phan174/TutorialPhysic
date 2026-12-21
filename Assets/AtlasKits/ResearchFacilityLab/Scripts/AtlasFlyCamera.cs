using UnityEngine;
#if ENABLE_INPUT_SYSTEM && ATLAS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AtlasKits.ResearchFacilityLab
{
    /// <summary>
    /// Simple demo fly camera (Built-in, URP and HDRP). Works with every "Active Input Handling" setting:
    /// Input System Package (New) and Both use UnityEngine.InputSystem (ATLAS_INPUT_SYSTEM is defined by the asmdef
    /// when com.unity.inputsystem is installed); Input Manager (Old) uses UnityEngine.Input. Compiles without the
    /// Input System package. Hold right mouse button to look, WASD to move, Q/E down/up, Shift = fast,
    /// mouse wheel = speed. Number keys 1-9 jump to the saved viewpoints, Tab cycles them, H hides the help.
    /// </summary>
    [AddComponentMenu("Atlas Kits/Fly Camera")]
    public class AtlasFlyCamera : MonoBehaviour
    {
        [System.Serializable]
        public struct Viewpoint
        {
            public string name;
            public Vector3 position;
            public Vector3 euler;
            public float fieldOfView;
        }

        [Tooltip("Product name shown in the help box")]
        public string kitTitle = "";
        public Viewpoint[] viewpoints = new Viewpoint[0];
        public float moveSpeed = 4f;
        public float fastMultiplier = 4f;
        public float lookSensitivity = 2.5f;
        public bool showHelp = true;

        int current;
        float yaw, pitch;
        Camera cam;

        enum K { D1, D2, D3, D4, D5, D6, D7, D8, D9, Tab, H, W, A, S, D, Q, E, Shift }

#if ENABLE_INPUT_SYSTEM && ATLAS_INPUT_SYSTEM
        const string Backend = "Input System";
        static readonly Key[] map = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9,
                                      Key.Tab, Key.H, Key.W, Key.A, Key.S, Key.D, Key.Q, Key.E, Key.LeftShift };
        static bool Down(K k) { var kb = Keyboard.current; return kb != null && kb[map[(int)k]].wasPressedThisFrame; }
        static bool Held(K k) { var kb = Keyboard.current; return kb != null && kb[map[(int)k]].isPressed; }
        static bool Looking() { var m = Mouse.current; return m != null && m.rightButton.isPressed; }
        static Vector2 LookDelta() { var m = Mouse.current; return m == null ? Vector2.zero : m.delta.ReadValue() * 0.1f; }
        static float Wheel()
        {
            var m = Mouse.current; if (m == null) return 0f;
            float y = m.scroll.ReadValue().y;
            return Mathf.Abs(y) > 10f ? y / 120f : y;   // Windows reports 120 per notch
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        const string Backend = "Input Manager";
        static readonly KeyCode[] map = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9,
                                          KeyCode.Tab, KeyCode.H, KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.Q, KeyCode.E, KeyCode.LeftShift };
        static bool Down(K k) => Input.GetKeyDown(map[(int)k]);
        static bool Held(K k) => Input.GetKey(map[(int)k]);
        static bool Looking() => Input.GetMouseButton(1);
        static Vector2 LookDelta() => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        static float Wheel() => Input.mouseScrollDelta.y;
#else
        // "Input System Package (New)" without the com.unity.inputsystem package: no input source, the camera stays put.
        const string Backend = "none (install the Input System package)";
        static bool Down(K k) => false;
        static bool Held(K k) => false;
        static bool Looking() => false;
        static Vector2 LookDelta() => Vector2.zero;
        static float Wheel() => 0f;
#endif

        void Start()
        {
            cam = GetComponent<Camera>();
            if (viewpoints != null && viewpoints.Length > 0) Apply(0);
            SyncAngles();
        }

        public void Apply(int i)
        {
            if (viewpoints == null || i < 0 || i >= viewpoints.Length) return;
            current = i;
            transform.position = viewpoints[i].position;
            transform.rotation = Quaternion.Euler(viewpoints[i].euler);
            if (cam == null) cam = GetComponent<Camera>();
            if (cam != null && viewpoints[i].fieldOfView > 1f) cam.fieldOfView = viewpoints[i].fieldOfView;
            SyncAngles();
        }

        void SyncAngles()
        {
            Vector3 e = transform.eulerAngles;
            yaw = e.y;
            pitch = e.x > 180f ? e.x - 360f : e.x;
        }

        void Update()
        {
            int nv = viewpoints != null ? viewpoints.Length : 0;
            for (int k = 0; k < 9; k++)
                if (Down((K)k)) Apply(k);
            if (Down(K.Tab) && nv > 0) Apply((current + 1) % nv);
            if (Down(K.H)) showHelp = !showHelp;

            if (Looking())
            {
                Vector2 d2 = LookDelta();
                yaw += d2.x * lookSensitivity;
                pitch = Mathf.Clamp(pitch - d2.y * lookSensitivity, -89f, 89f);
                transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }
            moveSpeed = Mathf.Clamp(moveSpeed * (1f + Wheel() * 0.1f), 0.5f, 80f);
            float s = moveSpeed * (Held(K.Shift) ? fastMultiplier : 1f) * Time.deltaTime;
            Vector3 d = Vector3.zero;
            if (Held(K.W)) d += transform.forward;
            if (Held(K.S)) d -= transform.forward;
            if (Held(K.D)) d += transform.right;
            if (Held(K.A)) d -= transform.right;
            if (Held(K.E)) d += Vector3.up;
            if (Held(K.Q)) d -= Vector3.up;
            transform.position += d * s;
        }

        void OnGUI()
        {
            if (!showHelp) return;
            string vp = (viewpoints != null && viewpoints.Length > 0) ? viewpoints[current].name : "-";
            string title = string.IsNullOrEmpty(kitTitle) ? "Atlas Kits" : kitTitle;
            GUI.Box(new Rect(10, 10, 460, 100),
                title + " demo  (H hides this)\n" +
                "RMB + mouse: look   WASD: move   Q/E: down/up\n" +
                "Shift: fast   Wheel: speed (" + moveSpeed.ToString("0.0") + " m/s)\n" +
                "1-9 / Tab: viewpoints   now: " + vp + "\n" +
                "Input: " + Backend);
        }
    }
}
