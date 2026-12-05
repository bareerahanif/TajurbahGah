using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// "Verify the laws of refraction of light using a glass slab" (pin method), as in the Punjab board practical notebook.
/// The student: identifies the apparatus, fixes the paper, places the slab and traces ABCD, removes it, marks X on AB,
/// draws the normal NN', draws the incident ray MX with the protractor, puts the slab back, fixes P and Q on MX,
/// looks through side CD and lines up R and S with P and Q seen through the glass, removes slab and pins,
/// joins S-R to meet CD at Y, joins X-Y (refracted ray), measures angle r and calculates n = sin i / sin r.
/// Three readings (30, 45, 60 degrees), then the mean refractive index, result and viva.
///
/// Setup: put this on an empty GameObject (PracticalUI is added automatically) and drag RefractionApparatus
/// (built with ReflectionApparatusBuilder, Kit = GlassSlab) into "Apparatus".
/// </summary>
[RequireComponent(typeof(PracticalUI))]
public class RefractionPractical : MonoBehaviour
{
    [Serializable]
    public class QuizQuestion
    {
        [TextArea] public string question;
        public string[] options;
        public int correctIndex;
        [TextArea] public string explanation;
    }

    [Header("Apparatus")]
    [Tooltip("The RefractionApparatus object made by ReflectionApparatusBuilder with Kit = GlassSlab")]
    public Transform apparatus;

    [Header("Readings")]
    public int[] anglesOfIncidence = { 30, 45, 60 };
    [Tooltip("Refractive index of the glass slab")]
    public float refractiveIndex = 1.5f;

    [Header("Camera")]
    public bool autoTopView = true;
    [Range(60f, 90f)] public float topViewTilt = 82f;
    [Range(0.9f, 1.5f)] public float topViewPadding = 1.05f;
    public float cameraMoveTime = 1.6f;
    [Range(1.5f, 6f)] public float maxZoom = 4f;
    [Tooltip("Height of the eye above the paper when looking through side CD (must be below the slab's top)")]
    public float eyeHeight = 0.011f;
    public float eyeDistance = 0.30f;
    [Range(1f, 4f)] public float eyeViewZoom = 2.0f;
    [Tooltip("Tilts the eye-level view down a little so the slab sits above the instruction card")]
    [Range(0f, 10f)] public float eyePitchDown = 4f;

    [Header("Ending")]
    public string exitSceneName = "PracticalSelectScene";

    [Header("Procedure text (Procedure button)")]
    [TextArea(12, 40)]
    public string procedureText =
        "<size=36><b><color=#FFFFFF>Aim</color></b></size>\n" +
        "To verify the laws of refraction of light using a glass slab.\n\n" +
        "<size=36><b><color=#FFFFFF>Materials required</color></b></size>\n" +
        "Glass slab, drawing board, thumb pins, common pins, sheet of paper, pencil, protractor and ruler.\n\n" +
        "<size=36><b><color=#FFFFFF>Laws of refraction</color></b></size>\n" +
        "1.  The incident ray, the refracted ray and the normal at the point of incidence all lie in the same plane.\n" +
        "2.  The ratio of the sine of the angle of incidence to the sine of the angle of refraction is constant (Snell’s law). This constant is the refractive index n:  n = sin i / sin r\n\n" +
        "<size=36><b><color=#FFFFFF>Procedure</color></b></size>\n" +
        "1.  Fix the paper on the drawing board with thumb pins.\n" +
        "2.  Place the glass slab on the paper and trace its boundary ABCD.\n" +
        "3.  Remove the slab. Mark a point X on AB and draw the normal NN′ at X.\n" +
        "4.  Draw the incident ray MX making an angle i with the normal.\n" +
        "5.  Fix two pins P and Q upright on MX, about 5 cm apart.\n" +
        "6.  Place the slab back exactly inside ABCD.\n" +
        "7.  Looking through the opposite side CD, fix pins R and S so that all four pins appear to lie in one straight line.\n" +
        "8.  Remove the slab and the pins. Mark and encircle the pin pricks.\n" +
        "9.  Join R and S and extend the line to meet CD at Y.\n" +
        "10. Join X and Y. XY is the refracted ray.\n" +
        "11. Measure the angle of incidence i (angle MXN) and the angle of refraction r (angle YXN′).\n" +
        "12. Find the refractive index n = sin i / sin r.\n" +
        "13. Repeat for two more angles of incidence and find the mean refractive index.\n\n" +
        "<size=36><b><color=#FFFFFF>Cautions</color></b></size>\n" +
        "•  Pins must be fixed vertically.\n" +
        "•  Use a sharp pencil for drawing work.\n" +
        "•  The direction of each ray should be marked with an arrowhead.\n" +
        "•  The pins should be about 5 cm apart.";

    [Header("Viva questions")]
    public QuizQuestion[] viva =
    {
        new QuizQuestion { question = "Why should the pins be fixed vertically?",
            options = new[] { "So they don't fall over", "So that the pins and their images can be lined up accurately", "To make the slab stay in place" },
            correctIndex = 1, explanation = "A tilted pin looks shifted, so lining up the pins would give a wrong ray direction." },
        new QuizQuestion { question = "When light goes from air into glass, how does it bend?",
            options = new[] { "Towards the normal", "Away from the normal", "It doesn't bend" },
            correctIndex = 0, explanation = "Glass is denser than air, so light slows down and bends towards the normal." },
        new QuizQuestion { question = "Which formula gives the refractive index of glass?",
            options = new[] { "n = sin r / sin i", "n = sin i / sin r", "n = i / r" },
            correctIndex = 1, explanation = "Snell’s law: n = sin i / sin r, which stays constant for a given pair of media." },
        new QuizQuestion { question = "A ray falls on the glass slab along the normal (i = 0°). What happens?",
            options = new[] { "It bends towards the normal", "It goes straight through without bending", "It is reflected back" },
            correctIndex = 1, explanation = "Light falling along the normal passes straight through without bending." },
        new QuizQuestion { question = "Compared with air, the speed of light in glass is:",
            options = new[] { "Greater", "The same", "Less" },
            correctIndex = 2, explanation = "Light travels more slowly in a denser medium such as glass." },
        new QuizQuestion { question = "The refractive index of ordinary glass is about:",
            options = new[] { "1.0", "1.5", "2.4" },
            correctIndex = 1, explanation = "Ordinary glass has a refractive index of about 1.5." },
    };

    // ============================================================ state

    enum Stage
    {
        None, Identify, FixPaper, PlaceSlab, TraceOutline, RemoveSlab, MarkX, MarkNormal, DrawNormal,
        MarkIncident, DrawIncident, ReplaceSlab, PlacePQ, PlaceRS, EyeView, RemoveItems, DrawEmergent, DrawRefracted,
        MeasureR, CalcN, Busy, Done
    }

    class Reading
    {
        public int i;
        public int rEntered;
        public float rTrue, rIdeal;
        public float nEntered;
        public float pq, rs;
    }

    PracticalUI _ui;
    PaperDrawing _draw;
    Camera _cam;
    Stage _stage;
    bool _started;
    static bool s_skipIntro;

    Transform _paper, _board, _slab, _protractor, _ruler, _pencil, _pinTray;
    Transform[] _pins = new Transform[4];          // 0 = P, 1 = Q (red), 2 = R, 3 = S (blue)
    readonly List<Transform> _drawingPins = new List<Transform>();
    readonly Dictionary<Transform, (Vector3 pos, Quaternion rot)> _home = new Dictionary<Transform, (Vector3, Quaternion)>();
    Transform _introPoint, _approachPoint, _practicalPoint;

    // paper space (x = right, y = towards the back of the board)
    Vector3 _c, _u, _w;
    float _hx, _hz, _thick;         // half length, half width of the slab outline; slab width (AB to CD)
    Vector2 _slabCentre = Vector2.zero;
    Vector2 _X;
    float _protR;
    int _outlineSide;

    readonly List<Reading> _readings = new List<Reading>();
    int _readingIndex;
    Reading _cur;
    Vector2 _incOut;                // unit direction from X back along the incident ray (towards M)
    float _incLen;
    float[] _pinS = new float[2];
    bool[] _pinPlaced = new bool[4];
    Vector2 _R, _S, _Yp, _Yideal, _eye2, _emDir;
    readonly List<GameObject> _readingLabels = new List<GameObject>();
    readonly List<GameObject> _eyeParts = new List<GameObject>();
    readonly List<Renderer> _hiddenPinParts = new List<Renderer>();
    int _wrongTries, _eyeChecks;
    GameObject _imageMarker;
    bool _slabRemoved;
    bool[] _pinRemoved = new bool[4];

    readonly Dictionary<string, Transform> _idItems = new Dictionary<string, Transform>();
    readonly Dictionary<string, (string title, string info)> _idText = new Dictionary<string, (string, string)>();
    readonly HashSet<string> _found = new HashSet<string>();
    string _selected;
    readonly Dictionary<string, InteractableHighlight> _hl = new Dictionary<string, InteractableHighlight>();
    readonly HashSet<Transform> _pressed = new HashSet<Transform>();

    enum DragKind { None, Pin, Slab, Line }
    DragKind _drag;
    Vector2 _lastDragScreen;
    int _dragPin;
    PaperDrawing.Line _dragLine, _dragLineLast;
    Vector2 _lineStart, _lineDir;
    float _lineTarget;
    Action<float> _lineDone;
    GameObject _startMarker;

    int _quizIndex, _score;

    float _baseFov;
    float _zoom = 1f;
    bool _camMoving;
    bool _multiTouch;
    float _lastPinch;
    Vector2 _lastMid;
    Vector2 _lastRight;

    const int TotalSteps = 10;
    float Px => 70f * Screen.height / 1080f;

    // ============================================================ setup

    void Awake()
    {
        _ui = GetComponent<PracticalUI>();
        _ui.introLabel = "PHYSICS PRACTICAL";
        _ui.introTitle = "Verify the Laws of Refraction Using a Glass Slab";
        _ui.introText = "Trace a ray of light through a glass slab with pins, measure the angles and find the refractive index of glass.";
        _ui.practicalTitle = "Laws of Refraction  ·  Glass Slab";
    }

    void Start()
    {
        _cam = Camera.main ? Camera.main : FindFirstObjectByType<Camera>();
        if (_cam) { _cam.nearClipPlane = 0.005f; _baseFov = _cam.fieldOfView; }

        if (!apparatus) { var a = GameObject.Find("RefractionApparatus"); if (a) apparatus = a.transform; }
        if (!apparatus) { Debug.LogError("[Refraction] Drag RefractionApparatus into the Apparatus slot."); return; }
        FindParts();
        if (!_slab) { Debug.LogError("[Refraction] No GlassSlab found. Set the builder's Kit to GlassSlab and click Build apparatus."); return; }
        SetupPaperSpace();
        SetupIdentification();

        var dgo = new GameObject("PaperDrawing");
        _draw = dgo.AddComponent<PaperDrawing>();
        _draw.Init(_paper, _paper.GetComponent<Renderer>().sharedMaterial.shader);

        foreach (var dp in _drawingPins) dp.position += Vector3.up * 0.015f;

        _ui.procedureText = procedureText;
        _ui.NextPressed += OnNext;
        _ui.BackPressed += () => { };
        _ui.RestartConfirmed += Restart;
        _ui.EndConfirmed += EndPractical;
        _ui.BeginPressed += OnBeginPressed;
        _ui.ThemeChanged += () => { RefreshGlow(); _ui.SetZoomButtons(true); };
        _ui.ZoomPressed += dir =>
        {
            if (dir == 0) ResetZoom();
            else ZoomAt(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f), dir > 0 ? 1.35f : 1f / 1.35f);
        };
        _ui.SetZoomButtons(true);

        _introPoint = Find("IntroCameraPoint");
        _approachPoint = Find("ApproachCameraPoint");
        _practicalPoint = Find("PracticalCameraPoint");

        if (s_skipIntro)
        {
            s_skipIntro = false;
            if (_cam)
            {
                if (autoTopView) { TopViewPose(out Vector3 tp, out Quaternion tr); _cam.transform.SetPositionAndRotation(tp, tr); }
                else if (_practicalPoint) _cam.transform.SetPositionAndRotation(_practicalPoint.position, _practicalPoint.rotation);
                _viewPos = _cam.transform.position; _viewRot = _cam.transform.rotation;
            }
            Begin();
        }
        else
        {
            if (_cam && _introPoint) _cam.transform.SetPositionAndRotation(_introPoint.position, _introPoint.rotation);
            _ui.ShowIntro();
        }
    }

    void OnDestroy() { Time.timeScale = 1f; }

    static Transform Find(string name) { var g = GameObject.Find(name); return g ? g.transform : null; }

    void FindParts()
    {
        _board = apparatus.Find("DrawingBoard");
        _paper = apparatus.Find("Paper");
        _slab = apparatus.Find("GlassSlab");
        _protractor = apparatus.Find("Protractor");
        _ruler = apparatus.Find("Ruler");
        _pencil = apparatus.Find("Pencil");
        _pinTray = apparatus.Find("PinTray");
        for (int k = 0; k < 4; k++) _pins[k] = apparatus.Find("Pin_P" + (k + 1));
        var dps = apparatus.Find("DrawingPins");
        if (dps) foreach (Transform t in dps) _drawingPins.Add(t);

        foreach (var t in new[] { _slab, _protractor, _ruler, _pencil, _pins[0], _pins[1], _pins[2], _pins[3] })
            if (t) _home[t] = (t.position, t.rotation);

        var pr = _protractor ? _protractor.GetComponent<BoxCollider>() : null;
        _protR = pr ? pr.size.x * 0.5f : 0.05f;
    }

    void SetupPaperSpace()
    {
        var r = _paper.GetComponent<Renderer>();
        _c = new Vector3(r.bounds.center.x, r.bounds.max.y, r.bounds.center.z);
        _u = _paper.right;
        _w = _paper.forward;
        var col = _slab.GetComponent<BoxCollider>();
        Vector3 size = col ? col.size : new Vector3(0.10f, 0.02f, 0.06f);
        _hx = size.x * 0.5f; _hz = size.z * 0.5f; _thick = size.z;
    }

    Vector3 W(Vector2 p) => _c + _u * p.x + _w * p.y;
    Vector2 P(Vector3 w) { Vector3 d = w - _c; return new Vector2(Vector3.Dot(d, _u), Vector3.Dot(d, _w)); }
    Quaternion PaperRot(float yaw = 0f) => Quaternion.LookRotation(_w, Vector3.up) * Quaternion.Euler(0, yaw, 0);

    // Slab outline corners (paper space): A back-left, B back-right, C front-right, D front-left
    Vector2 A => _slabCentre + new Vector2(-_hx, _hz);
    Vector2 B => _slabCentre + new Vector2(_hx, _hz);
    Vector2 C => _slabCentre + new Vector2(_hx, -_hz);
    Vector2 D => _slabCentre + new Vector2(-_hx, -_hz);
    float AB_y => _slabCentre.y + _hz;
    float CD_y => _slabCentre.y - _hz;

    void SetupIdentification()
    {
        void Add(string key, Transform t, string title, string info)
        {
            if (!t) return;
            _idItems[key] = t;
            _idText[key] = (title, info);
            var h = t.GetComponent<InteractableHighlight>();
            if (!h) h = t.gameObject.AddComponent<InteractableHighlight>();
            _hl[key] = h;
        }
        Add("board", _board, "Drawing board", "A flat board. The paper is fixed on it with thumb pins so it doesn't move.");
        Add("paper", _paper, "Sheet of paper", "The slab outline, the rays and the pin positions are all drawn on this sheet.");
        Add("slab", _slab, "Glass slab", "A rectangular block of glass. Light bends when it enters and leaves it.");
        Add("pins", _pinTray, "Common pins", "They mark the path of light. <color=#E03C3C><b>Red</b></color>: P and Q on the incident ray. <color=#3C64E0><b>Blue</b></color>: R and S on the emergent ray.");
        Add("protractor", _protractor, "Protractor", "Measures angles. The outer and inner scales both run from 0° to 180°, in opposite directions.");
        Add("ruler", _ruler, "Ruler", "Used to draw straight lines.");
        Add("pencil", _pencil, "Sharp pencil", "A sharp pencil draws thin lines, which gives more accurate angles.");
    }

    // ============================================================ start / camera

    void OnBeginPressed()
    {
        StartCoroutine(BeginRoutine());
    }

    IEnumerator BeginRoutine()
    {
        if (_cam)
        {
            if (_approachPoint) yield return MoveCamera(_approachPoint.position, _approachPoint.rotation, cameraMoveTime * 0.5f);
            yield return ToTopView();
        }
        Begin();
    }

    void Begin()
    {
        if (_started) return;
        _started = true;
        _ui.Show(true);
        GoIdentify();
    }

    IEnumerator MoveCamera(Vector3 pos, Quaternion rot, float time)
    {
        if (!_cam) yield break;
        _camMoving = true;
        Transform c = _cam.transform;
        Vector3 p0 = c.position; Quaternion r0 = c.rotation;
        float f0 = _cam.fieldOfView;
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float e = Mathf.SmoothStep(0f, 1f, t / time);
            c.SetPositionAndRotation(Vector3.Lerp(p0, pos, e), Quaternion.Slerp(r0, rot, e));
            _cam.fieldOfView = Mathf.Lerp(f0, _baseFov, e);
            yield return null;
        }
        c.SetPositionAndRotation(pos, rot);
        _cam.fieldOfView = _baseFov;
        _zoom = 1f;
        _viewPos = pos; _viewRot = rot;
        _camMoving = false;
    }

    Vector3 _viewPos;
    Quaternion _viewRot;

    // ------------------------------------------------------------ zoom & pan

    bool CanPan => _stage != Stage.EyeView && _stage != Stage.MeasureR;   // moving the eye would change what lines up

    void ResetZoom()
    {
        if (_camMoving || !_cam) return;
        StartCoroutine(MoveCamera(_viewPos, _viewRot, 0.35f));
    }

    /// <summary>Zoom by 'factor' (>1 = closer), keeping the point under 'screen' in the same place where possible.</summary>
    void ZoomAt(Vector2 screen, float factor)
    {
        if (_camMoving || !_cam) return;
        float newZoom = Mathf.Clamp(_zoom * factor, 1f, maxZoom);
        if (Mathf.Approximately(newZoom, _zoom)) return;
        bool hadA = PlaneWorld(screen, out Vector3 a);
        _zoom = newZoom;
        float halfBase = Mathf.Tan(_baseFov * 0.5f * Mathf.Deg2Rad);
        _cam.fieldOfView = 2f * Mathf.Atan(halfBase / _zoom) * Mathf.Rad2Deg;
        if (hadA && CanPan && PlaneWorld(screen, out Vector3 b)) MoveCam(a - b);
        if (_zoom <= 1.001f && CanPan) _cam.transform.position = _viewPos;
    }

    void PanBy(Vector2 screenDelta)
    {
        if (_camMoving || !_cam || !CanPan || _zoom <= 1.001f) return;
        Vector2 centre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        if (PlaneWorld(centre, out Vector3 a) && PlaneWorld(centre - screenDelta, out Vector3 b)) MoveCam(b - a);
    }

    void MoveCam(Vector3 worldDelta)
    {
        worldDelta.y = 0f;
        Vector3 p = _cam.transform.position + worldDelta;
        // Don't let the view wander off the board
        Vector3 off = p - _viewPos;
        float limU = 0.2f, limW = 0.16f;
        float du = Mathf.Clamp(Vector3.Dot(off, _u), -limU, limU);
        float dw = Mathf.Clamp(Vector3.Dot(off, _w), -limW, limW);
        _cam.transform.position = _viewPos + _u * du + _w * dw;
    }

    bool PlaneWorld(Vector2 screen, out Vector3 world)
    {
        world = default;
        var ray = _cam.ScreenPointToRay(screen);
        var plane = new Plane(Vector3.up, new Vector3(0, _draw ? _draw.SurfaceY : _c.y, 0));
        if (!plane.Raycast(ray, out float d)) return false;
        world = ray.GetPoint(d);
        return true;
    }

    /// <summary>Pinch / two-finger pan on phones, scroll wheel / right-drag in the editor. Returns true while two fingers are down.</summary>
    bool HandleZoomInput()
    {
        if (_camMoving || !_cam) return false;
        int touches = 0;
        Vector2 t0 = default, t1 = default;
        float scroll = 0f;
        bool rightHeld = false, rightDown = false;
        Vector2 mouse = default;

#if ENABLE_INPUT_SYSTEM
        var ts = UnityEngine.InputSystem.Touchscreen.current;
        if (ts != null)
        {
            foreach (var t in ts.touches)
            {
                if (!t.press.isPressed) continue;
                if (touches == 0) t0 = t.position.ReadValue(); else if (touches == 1) t1 = t.position.ReadValue();
                touches++;
            }
        }
        var ms = UnityEngine.InputSystem.Mouse.current;
        if (ms != null)
        {
            scroll = ms.scroll.ReadValue().y;
            rightHeld = ms.rightButton.isPressed;
            rightDown = ms.rightButton.wasPressedThisFrame;
            mouse = ms.position.ReadValue();
            if (Mathf.Abs(scroll) > 10f) scroll /= 120f;      // some platforms report 120 per notch
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        touches = Input.touchCount;
        if (touches >= 2) { t0 = Input.GetTouch(0).position; t1 = Input.GetTouch(1).position; }
        scroll = Input.mouseScrollDelta.y;
        rightHeld = Input.GetMouseButton(1);
        rightDown = Input.GetMouseButtonDown(1);
        mouse = Input.mousePosition;
#endif

        // Two fingers: pinch to zoom, move to pan
        if (touches >= 2)
        {
            float pinch = Vector2.Distance(t0, t1);
            Vector2 mid = (t0 + t1) * 0.5f;
            if (!_multiTouch)
            {
                _multiTouch = true;
                CancelDrag();
            }
            else
            {
                if (_lastPinch > 1f) ZoomAt(mid, pinch / _lastPinch);
                PanBy(mid - _lastMid);
            }
            _lastPinch = pinch;
            _lastMid = mid;
            return true;
        }
        if (_multiTouch)
        {
            if (touches == 0) _multiTouch = false;     // wait until every finger is lifted
            return true;
        }

        // Mouse: scroll to zoom towards the cursor, right-drag to pan
        if (Mathf.Abs(scroll) > 0.01f && !IsOverUI(mouse)) ZoomAt(mouse, Mathf.Pow(1.15f, scroll));
        if (rightDown) _lastRight = mouse;
        if (rightHeld) { PanBy(mouse - _lastRight); _lastRight = mouse; }
        return false;
    }

    void CancelDrag()
    {
        if (_drag == DragKind.Line && _dragLine != null) { _draw.Remove(_dragLine.go); _dragLine = null; }
        _drag = DragKind.None;
    }

    IEnumerator ToTopView()
    {
        if (autoTopView && _cam) { TopViewPose(out Vector3 p, out Quaternion r); yield return MoveCamera(p, r, cameraMoveTime * 0.6f); }
        else if (_practicalPoint) yield return MoveCamera(_practicalPoint.position, _practicalPoint.rotation, cameraMoveTime * 0.6f);
    }

    /// <summary>A view from almost straight above that fits the whole board into the part of the screen the UI doesn't cover.</summary>
    void TopViewPose(out Vector3 pos, out Quaternion rot)
    {
        var br = _board ? _board.GetComponent<Renderer>() : _paper.GetComponent<Renderer>();
        Bounds b = br.bounds;
        Vector3 centre = new Vector3(b.center.x, b.max.y, b.center.z);
        float halfW = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(_u.x), Mathf.Abs(_u.y), Mathf.Abs(_u.z))));
        float halfD = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(_w.x), Mathf.Abs(_w.y), Mathf.Abs(_w.z))));

        float vHalf = _cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float hHalf = Mathf.Atan(Mathf.Tan(vHalf) * _cam.aspect);
        // Usable screen: below the top bar (~9%) and above the tip strip + instruction card (~33%)
        const float top = 0.09f, bottom = 0.33f;
        float usable = 1f - top - bottom;
        float usableCentre = bottom + usable * 0.5f;              // as a fraction of screen height from the bottom

        float dW = halfW * topViewPadding / Mathf.Tan(hHalf);
        float dD = halfD * topViewPadding / (Mathf.Tan(vHalf) * usable);
        float dist = Mathf.Max(dW, dD);

        // Aim below the board centre so the board appears in the usable area, not the screen centre
        float visibleH = 2f * dist * Mathf.Tan(vHalf);
        Vector3 target = centre - _w * ((usableCentre - 0.5f) * visibleH);

        float tilt = topViewTilt * Mathf.Deg2Rad;
        Vector3 dir = Vector3.up * Mathf.Sin(tilt) - _w * Mathf.Cos(tilt);
        pos = target + dir * dist;
        rot = Quaternion.LookRotation(target - pos, _w);
    }

    IEnumerator MoveObj(Transform t, Vector3 pos, Quaternion rot, float time)
    {
        Vector3 p0 = t.position; Quaternion r0 = t.rotation;
        float k = 0f;
        while (k < time)
        {
            k += Time.deltaTime;
            float e = Mathf.SmoothStep(0f, 1f, k / time);
            t.SetPositionAndRotation(Vector3.Lerp(p0, pos, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.03f, Quaternion.Slerp(r0, rot, e));
            yield return null;
        }
        t.SetPositionAndRotation(pos, rot);
    }

    IEnumerator Home(Transform t, float time = 0.6f)
    {
        if (t == _protractor) FlipProtractorNumbers(false);
        if (t && _home.TryGetValue(t, out var h)) yield return MoveObj(t, h.pos, h.rot, time);
    }

    // ============================================================ UI helpers

    string ReadingTag => _cur != null ? $"  ·  Reading {_readingIndex + 1} of {anglesOfIncidence.Length} (angle <i>i</i> = {_cur.i}°)" : "";

    void Set(int step, string title, string body, PracticalUI.TipKind kind, string tip)
    {
        _ui.SetStep(step, TotalSteps, title, body);
        _ui.SetTip(kind, tip);
    }

    void Hint(string msg) => _ui.SetTip(PracticalUI.TipKind.Hint, msg);

    void GlowOnly(params string[] keys)
    {
        var set = new HashSet<string>(keys);
        foreach (var kv in _hl)
            kv.Value.SetHighlighted(set.Contains(kv.Key), _ui.highlightColor, false);
    }

    void RefreshGlow()
    {
        if (_stage == Stage.Identify) IdentifyGlow();
    }

    // ============================================================ main loop

    void Update()
    {
        if (!_started || _ui.IsBlocking) return;
        if (HandleZoomInput()) return;          // two fingers down: zooming only
        ReadPointer(out bool down, out bool held, out bool up, out Vector2 pos);

        if (down && !IsOverUI(pos)) OnPointerDown(pos);
        if (held && _drag != DragKind.None) OnDrag(pos);
        if (up && _drag != DragKind.None) OnPointerUp(pos);

        if (_startMarker)
            _startMarker.transform.localScale = new Vector3(1f, 0.02f, 1f) * (0.006f + Mathf.Sin(Time.time * 5f) * 0.0015f);
    }

    static void ReadPointer(out bool down, out bool held, out bool up, out Vector2 pos)
    {
        down = held = up = false; pos = default;
#if ENABLE_INPUT_SYSTEM
        var p = UnityEngine.InputSystem.Pointer.current;
        if (p != null)
        {
            pos = p.position.ReadValue();
            down = p.press.wasPressedThisFrame;
            held = p.press.isPressed;
            up = p.press.wasReleasedThisFrame;
            return;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        pos = Input.mousePosition;
        down = Input.GetMouseButtonDown(0);
        held = Input.GetMouseButton(0);
        up = Input.GetMouseButtonUp(0);
#endif
    }

    static bool IsOverUI(Vector2 pos)
    {
        if (EventSystem.current == null) return false;
        var data = new PointerEventData(EventSystem.current) { position = pos };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);
        return hits.Count > 0;
    }

    bool PaperHit(Vector2 screen, out Vector2 p)
    {
        p = default;
        if (!_cam) return false;
        var ray = _cam.ScreenPointToRay(screen);
        var plane = new Plane(Vector3.up, new Vector3(0, _draw.SurfaceY, 0));
        if (!plane.Raycast(ray, out float d)) return false;
        p = P(ray.GetPoint(d));
        return true;
    }

    float ScreenDist(Vector3 world, Vector2 screen)
    {
        Vector3 s = _cam.WorldToScreenPoint(world);
        if (s.z < 0) return float.MaxValue;
        return Vector2.Distance(new Vector2(s.x, s.y), screen);
    }

    int PickPin(Vector2 screen, int from, int to)
    {
        int best = -1; float bestD = Px * 1.2f;
        for (int k = from; k <= to; k++)
        {
            if (!_pins[k]) continue;
            float d = Mathf.Min(ScreenDist(_pins[k].position + Vector3.up * 0.015f, screen), ScreenDist(_pins[k].position, screen));
            if (d < bestD) { bestD = d; best = k; }
        }
        return best;
    }

    // ============================================================ pointer handling

    void OnPointerDown(Vector2 screen)
    {
        switch (_stage)
        {
            case Stage.Identify: TapIdentify(screen); break;
            case Stage.FixPaper: TapDrawingPin(screen); break;
            case Stage.RemoveSlab: TapRemoveSlab(screen); break;
            case Stage.MarkX: TapMarkX(screen); break;
            case Stage.MarkNormal: TapMarkNormal(screen); break;
            case Stage.MarkIncident: TapMarkIncident(screen); break;
            case Stage.TraceOutline:
            case Stage.DrawNormal:
            case Stage.DrawIncident:
            case Stage.DrawEmergent:
            case Stage.DrawRefracted:
                if (ScreenDist(W(_lineStart), screen) < Px * 1.3f) { _drag = DragKind.Line; OnDrag(screen); }
                else Hint("Start dragging from the glowing starting point.");
                break;
            case Stage.PlaceSlab:
            case Stage.ReplaceSlab:
                if (ScreenDist(_slab.position + Vector3.up * 0.01f, screen) < Px * 2.5f) _drag = DragKind.Slab;
                break;
            case Stage.PlacePQ:
                { int k = PickPin(screen, 0, 1); if (k >= 0) { _drag = DragKind.Pin; _dragPin = k; _lastDragScreen = screen; } }
                break;
            case Stage.PlaceRS:
            case Stage.EyeView:
                { int k = PickPin(screen, 2, 3); if (k >= 0) { _drag = DragKind.Pin; _dragPin = k; _lastDragScreen = screen; } }
                break;
            case Stage.RemoveItems: TapRemove(screen); break;
        }
    }

    void OnDrag(Vector2 screen)
    {
        if (!PaperHit(screen, out Vector2 p)) return;
        switch (_drag)
        {
            case DragKind.Pin:
                if (_stage == Stage.EyeView)
                {
                    // Left/right = sideways across the line of sight (precise).
                    // Up/down = further away or closer along the line of sight, so the pins can be spread apart.
                    Vector2 c = P(_pins[_dragPin].position);
                    Vector2 look = -_emDir;                     // from the eye towards the slab or mirror
                    Vector2 side = new Vector2(look.y, -look.x);
                    float dy = (screen.y - _lastDragScreen.y) * 0.00025f * (1080f / Mathf.Max(1, Screen.height));
                    p = c + side * Vector2.Dot(p - c, side) + look * dy;
                }
                _lastDragScreen = screen;
                _pins[_dragPin].SetPositionAndRotation(W(p), PaperRot());
                break;
            case DragKind.Slab:
                _slab.SetPositionAndRotation(W(p), PaperRot());
                break;
            case DragKind.Line:
                float len = Mathf.Clamp(Vector2.Dot(p - _lineStart, _lineDir), 0f, _lineTarget);
                Vector2 end = _lineStart + _lineDir * len;
                if (_dragLine == null) _dragLine = _draw.DrawLine(W(_lineStart), W(end));
                else _draw.SetLine(_dragLine, W(_lineStart), W(end));
                PencilAt(W(end));
                break;
        }
    }

    void OnPointerUp(Vector2 screen)
    {
        var kind = _drag;
        _drag = DragKind.None;
        PaperHit(screen, out Vector2 p);
        switch (kind)
        {
            case DragKind.Line:
                float len = _dragLine != null ? Vector2.Distance(P(_dragLine.a), P(_dragLine.b)) : 0f;
                if (len >= _lineTarget * 0.85f)
                {
                    _draw.SetLine(_dragLine, W(_lineStart), W(_lineStart + _lineDir * _lineTarget));
                    var cb = _lineDone;
                    _dragLineLast = _dragLine;
                    _dragLine = null;
                    RemoveStartMarker();
                    StartCoroutine(Home(_pencil, 0.4f));
                    StartCoroutine(Home(_ruler, 0.5f));
                    cb?.Invoke(_lineTarget);
                }
                else
                {
                    if (_dragLine != null) { _draw.Remove(_dragLine.go); _dragLine = null; }
                    Hint("Keep dragging all the way to draw the full line.");
                }
                break;
            case DragKind.Slab: DropSlab(); break;
            case DragKind.Pin:
                // Use where the pin actually is (it may have been held to sideways-only movement), not the raw finger position
                p = P(_pins[_dragPin].position);
                if (_stage == Stage.PlacePQ) DropPQ(_dragPin, p);
                else if (_stage == Stage.PlaceRS) DropRSTop(_dragPin, p);
                else DropRSEye(_dragPin, p);
                break;
        }
    }

    void PencilAt(Vector3 tip)
    {
        if (!_pencil) return;
        // Leans over to the right (like a right-handed student's pencil), so it doesn't hide the paper
        Vector3 tipDir = (Vector3.down * 0.55f - _u * 0.8f - _w * 0.15f).normalized;
        _pencil.rotation = Quaternion.FromToRotation(Vector3.right, tipDir);
        _pencil.position = tip - tipDir * 0.0925f;
    }

    void StartLine(Vector2 start, Vector2 dir, float length, Action<float> done, bool useRuler = true)
    {
        _lineStart = start; _lineDir = dir.normalized; _lineTarget = length; _lineDone = done;
        _dragLine = null;
        if (!useRuler) { ShowStartMarker(start); return; }
        // Ruler slides along the line
        Vector3 d3 = (W(start + _lineDir) - W(start)).normalized;
        Quaternion rr = Quaternion.LookRotation(Vector3.Cross(d3, Vector3.up), Vector3.up);
        StartCoroutine(MoveObj(_ruler, W(start) - d3 * 0.005f + Vector3.Cross(d3, Vector3.up) * 0.0015f + Vector3.up * 0.0002f, rr, 0.5f));
        ShowStartMarker(start);
    }

    void ShowStartMarker(Vector2 p)
    {
        RemoveStartMarker();
        _startMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        _startMarker.name = "StartMarker";
        Destroy(_startMarker.GetComponent<Collider>());
        _startMarker.transform.position = W(p) + Vector3.up * 0.0004f;
        var m = new Material(_paper.GetComponent<Renderer>().sharedMaterial.shader);
        Color c = _ui.highlightColor;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * 0.6f);
        _startMarker.GetComponent<Renderer>().sharedMaterial = m;
    }

    void RemoveStartMarker() { if (_startMarker) Destroy(_startMarker); _startMarker = null; }

    // ============================================================ step 1: identify

    void GoIdentify()
    {
        _stage = Stage.Identify;
        IdentifyText();
        IdentifyGlow();
        _ui.SetNav(false, _found.Count >= _idItems.Count, "Next");
    }

    void IdentifyText()
    {
        string list = "";
        foreach (var kv in _idText)
        {
            bool f = _found.Contains(kv.Key);
            list += (f ? $"<color=#2EC4B6>●</color> <b>{kv.Value.title}</b>" : $"<alpha=#88>○ {kv.Value.title}<alpha=#FF>") + "    ";
        }
        string head = _found.Count >= _idItems.Count ? "All apparatus identified. Tap Next." : $"Tap each item to identify it ({_found.Count} of {_idItems.Count}):";
        Set(1, "Identify the apparatus", head + "\n<size=80%>" + list + "</size>", PracticalUI.TipKind.Tip,
            "Every item here is used in the real board practical. Tap each glowing item.");
    }

    void IdentifyGlow()
    {
        foreach (var kv in _hl)
        {
            if (kv.Key == _selected) kv.Value.SetHighlighted(true, _ui.foundColor, false);
            else if (!_found.Contains(kv.Key)) kv.Value.SetHighlighted(true, _ui.highlightColor, false);
            else kv.Value.SetHighlighted(false);
        }
    }

    void TapIdentify(Vector2 screen)
    {
        if (!Physics.Raycast(_cam.ScreenPointToRay(screen), out RaycastHit hit, 10f)) return;
        foreach (var kv in _idItems)
        {
            bool match = hit.transform == kv.Value || hit.transform.IsChildOf(kv.Value);
            if (kv.Key == "pins") foreach (var pin in _pins) if (pin && (hit.transform == pin || hit.transform.IsChildOf(pin))) match = true;
            if (!match) continue;
            _found.Add(kv.Key);
            _selected = kv.Key;
            _ui.ShowLabel(kv.Value, _idText[kv.Key].title, _idText[kv.Key].info, _ui.foundColor);
            IdentifyText();
            IdentifyGlow();
            if (_found.Count >= _idItems.Count) _ui.SetNav(false, true, "Next");
            return;
        }
    }

    // ============================================================ step 2: fix the paper

    void GoFixPaper()
    {
        _ui.HideLabel();
        _selected = null;
        GlowOnly();
        _stage = Stage.FixPaper;
        Set(2, "Fix the paper", "Tap each of the four drawing pins to press it in and fix the paper to the board.",
            PracticalUI.TipKind.Tip, "The paper must not move during the practical, or your angles will be wrong.");
        _ui.SetNav(false, false);
    }

    void TapDrawingPin(Vector2 screen)
    {
        Transform best = null; float bestD = Px * 1.4f;
        foreach (var dp in _drawingPins)
        {
            if (_pressed.Contains(dp)) continue;
            float d = ScreenDist(dp.position, screen);
            if (d < bestD) { bestD = d; best = dp; }
        }
        if (!best) return;
        _pressed.Add(best);
        StartCoroutine(PressPin(best));
    }

    IEnumerator PressPin(Transform dp)
    {
        Vector3 a = dp.position, b = a - Vector3.up * 0.015f;
        float t = 0f;
        while (t < 0.15f) { t += Time.deltaTime; dp.position = Vector3.Lerp(a, b, t / 0.15f); yield return null; }
        dp.position = b;
        if (_pressed.Count >= _drawingPins.Count) GoPlaceSlab();
        else _ui.SetTip(PracticalUI.TipKind.Tip, $"{_pressed.Count} of {_drawingPins.Count} pins pressed in.");
    }

    // ============================================================ step 3: slab outline ABCD

    void GoPlaceSlab()
    {
        _stage = Stage.PlaceSlab;
        Set(3, "Place the slab and trace ABCD", "Drag the glass slab onto the <b>middle of the paper</b>.",
            PracticalUI.TipKind.Tip, "Lay the slab flat on its widest face.");
        _ui.SetNav(false, false);
        GlowOnly("slab");
    }

    void DropSlab()
    {
        Vector2 p = P(_slab.position);
        if (Vector2.Distance(p, _slabCentre) > 0.035f)
        {
            Hint(_stage == Stage.PlaceSlab ? "Put the slab in the middle of the paper." : "Put the slab back exactly inside the outline ABCD.");
            StartCoroutine(Home(_slab, 0.4f));
            return;
        }
        _slab.SetPositionAndRotation(W(_slabCentre), PaperRot());
        GlowOnly();
        if (_stage == Stage.PlaceSlab) GoTraceOutline();
        else GoPlacePQ();
    }

    void GoTraceOutline()
    {
        _stage = Stage.TraceOutline;
        _outlineSide = 0;
        Set(3, "Place the slab and trace ABCD", "Hold the slab still and trace round it with the pencil. Drag along each edge from the glowing point.",
            PracticalUI.TipKind.Tip, "Trace close to the glass so the outline is the exact size of the slab.");
        TraceNextSide();
    }

    void TraceNextSide()
    {
        Vector2[] corners = { A, B, C, D, A };
        string[] names = { "A", "B", "C", "D" };
        Vector2[] labelOff = { new Vector2(-0.007f, 0.007f), new Vector2(0.007f, 0.007f), new Vector2(0.007f, -0.007f), new Vector2(-0.007f, -0.007f) };
        if (_outlineSide >= 4)
        {
            for (int k = 0; k < 4; k++) _draw.Label(names[k], W(corners[k] + labelOff[k]));
            GoRemoveSlab();
            return;
        }
        Vector2 a = corners[_outlineSide], b = corners[_outlineSide + 1];
        _ui.SetTip(PracticalUI.TipKind.Tip, $"Edge {_outlineSide + 1} of 4.");
        StartLine(a, b - a, Vector2.Distance(a, b), _ => { _outlineSide++; TraceNextSide(); }, false);
    }

    void GoRemoveSlab()
    {
        _stage = Stage.RemoveSlab;
        Set(3, "Place the slab and trace ABCD", "Outline ABCD is done. Tap the slab to <b>remove</b> it.",
            PracticalUI.TipKind.Tip, "You'll put it back exactly inside this outline later.");
        GlowOnly("slab");
    }

    void TapRemoveSlab(Vector2 screen)
    {
        if (ScreenDist(_slab.position + Vector3.up * 0.01f, screen) > Px * 2.5f) return;
        GlowOnly();
        StartCoroutine(Home(_slab, 0.6f));
        GoMarkX();
    }

    // ============================================================ step 4: X and the normal

    void GoMarkX()
    {
        _stage = Stage.MarkX;
        Set(4, "Mark X and draw the normal NN′", "Tap a point on <b>AB</b>, a little to the <b>left</b> of its middle, to mark the point of incidence X.",
            PracticalUI.TipKind.Tip, "Left of the middle, so the ray comes out through the opposite side CD.");
    }

    void TapMarkX(Vector2 screen)
    {
        if (!PaperHit(screen, out Vector2 p)) return;
        if (Mathf.Abs(p.y - AB_y) > 0.012f) { Hint("Tap on the line AB (the back edge of the outline)."); return; }
        float rel = p.x - _slabCentre.x;
        if (rel > 0.0f || rel < -_hx * 0.8f) { Hint("Choose a point on AB a little to the left of its middle."); return; }
        _X = new Vector2(Mathf.Round(p.x * 1000f) / 1000f, AB_y);
        _draw.Dot(W(_X));
        _draw.Label("X", W(_X + new Vector2(0.008f, 0.006f)));
        GoMarkNormal();
    }

    IEnumerator PlaceProtractorAt(Vector2 p, bool scaleTowardsBack)
    {
        // Baseline along AB, centre on X; scale towards the back (incident side) or the front (inside the outline)
        FlipProtractorNumbers(!scaleTowardsBack);
        yield return MoveObj(_protractor, W(p) + Vector3.up * 0.0003f, PaperRot(scaleTowardsBack ? 0f : 180f), 0.6f);
    }

    bool _protFlipped;

    void FlipProtractorNumbers(bool flipped)
    {
        if (_protFlipped == flipped || !_protractor) return;
        _protFlipped = flipped;
        var nums = _protractor.Find("Numbers");
        if (!nums) return;
        foreach (Transform t in nums) t.localRotation = t.localRotation * Quaternion.Euler(0, 0, 180);
    }

    IEnumerator ProtractorCloseUp(Vector2 centre, bool scaleTowardsBack)
    {
        Vector3 target = W(centre + new Vector2(0, (scaleTowardsBack ? 1f : -1f) * _protR * 0.5f)) - _w * 0.025f;
        Vector3 pos = target + Vector3.up * 0.15f - _w * 0.03f;
        yield return MoveCamera(pos, Quaternion.LookRotation(target - pos, _w), cameraMoveTime * 0.6f);
    }

    void GoMarkNormal()
    {
        _stage = Stage.Busy;
        Set(4, "Mark X and draw the normal NN′", "The protractor is placed with its centre on X and its baseline on AB. Tap the <b>90°</b> mark.",
            PracticalUI.TipKind.Tip, "The normal is the line at 90° to AB. Both angles are measured from it.");
        StartCoroutine(Routine());
        IEnumerator Routine()
        {
            yield return PlaceProtractorAt(_X, true);
            yield return ProtractorCloseUp(_X, true);
            _stage = Stage.MarkNormal;
        }
    }

    // Angle between v and the normal, on the back side (+y) or the front side (-y)
    static float AngleFromNormal(Vector2 v, bool back) => Mathf.Atan2(Mathf.Abs(v.x), back ? v.y : -v.y) * Mathf.Rad2Deg;

    void TapMarkNormal(Vector2 screen)
    {
        if (!PaperHit(screen, out Vector2 p)) return;
        Vector2 v = p - _X;
        if (v.y <= 0 || v.magnitude < _protR * 0.6f) { Hint("Tap on the protractor's scale, at the 90° mark."); return; }
        float a = AngleFromNormal(v, true);
        if (a > 2f) { Hint($"That mark is {Mathf.RoundToInt(a)}° away from 90°. Tap exactly at the 90° mark."); return; }
        Vector2 nTop = _X + new Vector2(0, 0.06f);
        var dot = _draw.Dot(W(_X + new Vector2(0, _protR + 0.004f)));
        _stage = Stage.Busy;
        StartCoroutine(Routine());
        IEnumerator Routine()
        {
            yield return Home(_protractor);
            yield return ToTopView();
            _stage = Stage.DrawNormal;
            Set(4, "Mark X and draw the normal NN′", "Draw the normal: drag from the glowing point down through your mark and X, all the way to CD.",
                PracticalUI.TipKind.Tip, "The normal goes on both sides of AB: N outside the slab, N′ inside it.");
            StartLine(nTop, Vector2.down, nTop.y - CD_y, _ =>
            {
                _draw.Remove(dot);
                _draw.Label("N", W(nTop + new Vector2(0.007f, 0.004f)));
                _draw.Label("N′", W(new Vector2(_X.x + 0.008f, CD_y + 0.006f)));
                StartReading(0);
            });
        }
    }

    // ============================================================ readings

    void StartReading(int index)
    {
        _readingIndex = index;
        _cur = new Reading { i = anglesOfIncidence[index] };
        float ri = _cur.i * Mathf.Deg2Rad;
        _cur.rIdeal = Mathf.Asin(Mathf.Sin(ri) / refractiveIndex) * Mathf.Rad2Deg;
        _readings.Add(_cur);
        _pinPlaced = new bool[4];
        foreach (var l in _readingLabels) if (l) _draw.Remove(l);
        _readingLabels.Clear();
        GoMarkIncident();
    }

    // ============================================================ step 5: incident ray

    void GoMarkIncident()
    {
        _stage = Stage.Busy;
        _wrongTries = 0;
        Set(5, "Draw the incident ray MX" + ReadingTag,
            $"Mark a point at <b>{_cur.i}° from the normal</b>, on the <b>left</b> of the normal, by tapping the protractor's scale.",
            PracticalUI.TipKind.Tip, "Careful: angle <i>i</i> is measured from the NORMAL, not from AB.");
        _ui.SetNav(false, false);
        StartCoroutine(Routine());
        IEnumerator Routine()
        {
            yield return ToTopView();
            yield return PlaceProtractorAt(_X, true);
            yield return ProtractorCloseUp(_X, true);
            _stage = Stage.MarkIncident;
        }
    }

    void TapMarkIncident(Vector2 screen)
    {
        if (!PaperHit(screen, out Vector2 p)) return;
        Vector2 v = p - _X;
        if (v.y <= 0 || v.magnitude < _protR * 0.6f) { Hint("Tap on the protractor's scale, near its edge."); return; }
        if (v.x > 0) { Hint("Draw the incident ray on the LEFT of the normal, so it crosses the slab to the right."); return; }
        float a = AngleFromNormal(v, true);
        int i = _cur.i;
        if (Mathf.Abs(a - i) <= 1.5f)
        {
            float rad = i * Mathf.Deg2Rad;
            _incOut = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad));
            // Long enough to fit two pins 5 cm apart, short enough to stay on the paper
            _incLen = Mathf.Min(0.068f / Mathf.Cos(rad), (_X.x + 0.14f) / Mathf.Max(0.01f, Mathf.Sin(rad)), 0.13f);
            var dot = _draw.Dot(W(_X + _incOut * (_protR + 0.004f)));
            _stage = Stage.Busy;
            StartCoroutine(Routine());
            IEnumerator Routine()
            {
                yield return Home(_protractor);
                yield return ToTopView();
                _stage = Stage.DrawIncident;
                Set(5, "Draw the incident ray MX" + ReadingTag, "Join X to your mark: drag from X along the ruler, past the mark.",
                    PracticalUI.TipKind.Tip, "This is the path of the light coming towards the slab.");
                StartLine(_X, _incOut, _incLen, _ =>
                {
                    _draw.Remove(dot);
                    _draw.Arrow(W(_X + _incOut * (_incLen * 0.55f)), W(_X) - W(_X + _incOut));
                    _readingLabels.Add(_draw.Label("M", W(_X + _incOut * (_incLen + 0.007f))));
                    GoReplaceSlab();
                });
            }
            return;
        }
        if (Mathf.Abs(a - (90 - i)) <= 1.5f)
        {
            Hint($"That's {i}° from AB, a very common mistake! Angle <i>i</i> is measured from the normal (the 90 mark). Count {i}° from 90: that's the {90 + i} on the black outer scale.");
            return;
        }
        _wrongTries++;
        string help = _wrongTries >= 2 ? $" On this protractor that's the <b>{90 + i}</b> on the black outer scale (or {90 - i} on the red inner scale)." : "";
        Hint($"That mark is {Mathf.RoundToInt(a)}° from the normal. You need exactly {i}°.{help}");
    }

    // ============================================================ step 6: slab back, P and Q

    void GoReplaceSlab()
    {
        _stage = Stage.ReplaceSlab;
        Set(6, "Place the slab back and fix P and Q" + ReadingTag, "Drag the glass slab back <b>exactly inside the outline ABCD</b>.",
            PracticalUI.TipKind.Tip, "If the slab isn't exactly on the outline, your angle of refraction will be wrong.");
        _ui.SetNav(false, false);
        GlowOnly("slab");
    }

    PaperDrawing.Line _incLine;

    void GoPlacePQ()
    {
        _incLine = _dragLineLast;
        _stage = Stage.PlacePQ;
        Set(6, "Place the slab back and fix P and Q" + ReadingTag, "Drag the two <color=#E03C3C><b>red</b></color> pins onto the <b>glowing line MX</b>, about 5 cm apart.",
            PracticalUI.TipKind.Tip, "P goes further from the slab, Q nearer to it.");
        GlowOnly("pins");
        _draw.Highlight(_incLine, _ui.highlightColor);
    }

    void DropPQ(int k, Vector2 p)
    {
        Vector2 v = p - _X;
        float s = Vector2.Dot(v, _incOut);
        float perp = Mathf.Abs(v.x * _incOut.y - v.y * _incOut.x);
        if (perp > 0.015f || s < 0.012f || s > _incLen + 0.01f)
        {
            Hint("Put the pin exactly on the incident ray MX.");
            _pinPlaced[k] = false;
            StartCoroutine(Home(_pins[k], 0.4f));
            return;
        }
        s = Mathf.Clamp(s, 0.012f, _incLen);
        _pins[k].SetPositionAndRotation(W(_X + _incOut * s), PaperRot());
        _pinS[k] = s;
        _pinPlaced[k] = true;
        if (_pinPlaced[0] && _pinPlaced[1])
        {
            float gap = Mathf.Abs(_pinS[0] - _pinS[1]);
            _cur.pq = gap;
            if (gap < 0.045f)
                _ui.SetTip(PracticalUI.TipKind.Hint, $"Your pins are only {gap * 100f:0.0} cm apart. They should be about 5 cm apart. Move one, or tap Next to continue anyway.");
            else
                _ui.SetTip(PracticalUI.TipKind.Tip, $"Good: the pins are {gap * 100f:0.0} cm apart.");
            GlowOnly();
            _ui.SetNav(false, true, "Next: fix R and S");
        }
    }

    // ============================================================ step 7: R and S

    void GoPlaceRS()
    {
        _draw.Highlight(_incLine, null);
        // P = the pin further from X, Q = the nearer one
        if (_pinS[0] < _pinS[1])
        {
            var tmp = _pins[0]; _pins[0] = _pins[1]; _pins[1] = tmp;
            float ts = _pinS[0]; _pinS[0] = _pinS[1]; _pinS[1] = ts;
        }
        _stage = Stage.PlaceRS;
        _pinPlaced[2] = _pinPlaced[3] = false;
        Set(7, "Fix pins R and S" + ReadingTag,
            "Drag the two <color=#3C64E0><b>blue</b></color> pins onto the paper on the <b>other side of the slab</b> (below CD), roughly where the light will come out. You'll line them up exactly next.",
            PracticalUI.TipKind.Tip, "Put R nearer to CD and S further away, about 5 cm apart.");
        _ui.SetNav(false, false);
        GlowOnly("pins");
    }

    void DropRSTop(int k, Vector2 p)
    {
        bool onPaper = Mathf.Abs(p.x) < 0.145f && p.y > -0.103f;
        if (!onPaper || p.y > CD_y - 0.01f)
        {
            Hint("Put the blue pins on the paper on the far side of the slab, below the line CD.");
            _pinPlaced[k] = false;
            StartCoroutine(Home(_pins[k], 0.4f));
            return;
        }
        _pins[k].SetPositionAndRotation(W(p), PaperRot());
        _pinPlaced[k] = true;
        if (_pinPlaced[2] && _pinPlaced[3])
        {
            GlowOnly();
            _ui.SetTip(PracticalUI.TipKind.Tip, "Now look through the side CD of the slab to line them up.");
            _ui.SetNav(false, true, "Look through the slab");
        }
    }

    void GoEyeView()
    {
        _stage = Stage.Busy;
        _ui.SetNav(false, false);
        _eyeChecks = 0;
        StartCoroutine(Routine());
        IEnumerator Routine()
        {
            // True path of the light through this slab
            float ri = _cur.i * Mathf.Deg2Rad, rr = _cur.rIdeal * Mathf.Deg2Rad;
            _emDir = new Vector2(Mathf.Sin(ri), -Mathf.Cos(ri));                    // emergent ray, parallel to the incident ray
            _Yideal = new Vector2(_X.x + Mathf.Tan(rr) * _thick, CD_y);
            _eye2 = _Yideal + _emDir * eyeDistance;

            Vector3 eye = W(_eye2) + Vector3.up * eyeHeight;
            Vector3 look = W(_Yideal - _emDir * 0.03f) + Vector3.up * 0.008f;
            Quaternion rot = Quaternion.LookRotation(look - eye, Vector3.up) * Quaternion.Euler(eyePitchDown, 0, 0);
            yield return MoveCamera(eye, rot, cameraMoveTime * 0.8f);
            ShowRefractedImages();
            _ui.SetCompact(true);

            _zoom = eyeViewZoom;
            _cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(_baseFov * 0.5f * Mathf.Deg2Rad) / _zoom) * Mathf.Rad2Deg;

            _stage = Stage.EyeView;
            Set(7, "Fix pins R and S" + ReadingTag,
                "You're looking through side CD. Drag the <color=#3C64E0><b>blue</b></color> pins sideways until R, S and the bottoms of P and Q <b>seen through the glass</b> look like one straight line.",
                PracticalUI.TipKind.Tip, "Drag left/right to line up with the BOTTOMS of P and Q through the glass. Drag up/down to move a pin further or closer.");
            _ui.SetNav(false, true, "They're in line");
        }
    }

    /// <summary>
    /// Through the slab, the lower parts of P and Q appear shifted sideways; the tops above the slab are seen directly.
    /// This builds that 'broken pin' view: real tops at the real positions, shifted bottoms where the glass makes them appear.
    /// </summary>
    void ShowRefractedImages()
    {
        ClearRefractedImages();
        SetSlabClear(true);
        HideClutter(true);
        float slabTop = 0.02f;
        var sc = _slab.GetComponent<BoxCollider>();
        if (sc) slabTop = sc.size.y;

        Vector2 xy = _Yideal - _X;
        Vector2 shift = xy - Vector2.Dot(xy, _emDir) * _emDir;       // sideways shift of the ray (lateral displacement)

        for (int k = 0; k < 2; k++)
        {
            Transform pin = _pins[k];
            Material shaftMat = null, headMat = null;
            float headSize = 0.003f, pinLen = 0.03f, radius = 0.0006f;
            var shaftT = pin.Find("Shaft"); var headT = pin.Find("Head");
            if (shaftT) { var r = shaftT.GetComponent<Renderer>(); if (r) shaftMat = r.sharedMaterial; var mf = shaftT.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) { pinLen = mf.sharedMesh.bounds.size.y; radius = mf.sharedMesh.bounds.size.x * 0.5f; } }
            if (headT) { var r = headT.GetComponent<Renderer>(); if (r) headMat = r.sharedMaterial; headSize = headT.localScale.x; }

            foreach (var r in pin.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; _hiddenPinParts.Add(r); }
            radius *= 1.4f;
            if (shaftMat)
            {
                shaftMat = new Material(shaftMat);
                if (shaftMat.HasProperty("_BaseColor")) shaftMat.SetColor("_BaseColor", new Color(0.32f, 0.33f, 0.36f));
                if (shaftMat.HasProperty("_Metallic")) shaftMat.SetFloat("_Metallic", 0.3f);
                if (shaftMat.HasProperty("_Smoothness")) shaftMat.SetFloat("_Smoothness", 0.4f);
            }

            Vector3 real = pin.position;
            Vector3 seen = W(P(real) + shift);
            // Bottom part, seen through the glass (shifted)
            _eyeParts.Add(PinPiece(seen, 0f, slabTop, radius, shaftMat));
            // Top part, seen directly over the slab (not shifted)
            _eyeParts.Add(PinPiece(real, slabTop, pinLen, radius, shaftMat));
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(head.GetComponent<Collider>());
            head.transform.position = real + Vector3.up * pinLen;
            head.transform.localScale = Vector3.one * headSize;
            if (headMat) head.GetComponent<Renderer>().sharedMaterial = headMat;
            _eyeParts.Add(head);
        }

        if (_imageMarker) Destroy(_imageMarker);
        _imageMarker = new GameObject("ImageMarker");
        _imageMarker.transform.position = W(P(_pins[1].position) + shift) + Vector3.up * 0.008f;
        _ui.ShowFocusRing(_imageMarker.transform, Vector3.zero, "Through the glass");
    }

    GameObject PinPiece(Vector3 basePos, float from, float to, float radius, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(go.GetComponent<Collider>());
        float h = Mathf.Max(0.0005f, to - from);
        go.transform.position = basePos + Vector3.up * (from + h * 0.5f);
        go.transform.localScale = new Vector3(radius * 2f, h * 0.5f, radius * 2f);
        if (m) go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    readonly List<Renderer> _hiddenSlabParts = new List<Renderer>();
    readonly List<GameObject> _slabOutline = new List<GameObject>();
    Material _glassMat;
    Color _glassColor;

    /// <summary>While looking through the slab, make the glass nearly clear and hide its tinted edge strips.</summary>
    void SetSlabClear(bool clear)
    {
        if (!_slab) return;
        if (clear)
        {
            foreach (var r in _slab.GetComponentsInChildren<Renderer>())
            {
                if (r.name == "Glass")
                {
                    _glassMat = r.material;
                    _glassColor = _glassMat.HasProperty("_BaseColor") ? _glassMat.GetColor("_BaseColor") : _glassMat.color;
                    if (_glassMat.HasProperty("_BaseColor")) _glassMat.SetColor("_BaseColor", new Color(0.85f, 0.97f, 0.94f, 0.12f));
                }
                else if (r.name.StartsWith("Edge") && r.enabled) { r.enabled = false; _hiddenSlabParts.Add(r); }
            }
            BuildSlabOutline();
        }
        else
        {
            if (_glassMat && _glassMat.HasProperty("_BaseColor")) _glassMat.SetColor("_BaseColor", _glassColor);
            foreach (var r in _hiddenSlabParts) if (r) r.enabled = true;
            _hiddenSlabParts.Clear();
            foreach (var g in _slabOutline) if (g) Destroy(g);
            _slabOutline.Clear();
        }
    }

    /// <summary>Thin bars along the slab's 12 edges, so the clear block is easy to see.</summary>
    void BuildSlabOutline()
    {
        foreach (var g in _slabOutline) if (g) Destroy(g);
        _slabOutline.Clear();
        var col = _slab.GetComponent<BoxCollider>();
        Vector3 sz = col ? col.size : new Vector3(0.10f, 0.02f, 0.06f);
        float hx = sz.x * 0.5f, hz = sz.z * 0.5f, h = sz.y, t = 0.0009f;

        Material m = _glassMat ? new Material(_glassMat) : null;
        if (m && m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.55f, 0.82f, 0.76f, 0.85f));

        void Bar(Vector3 centre, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = "OutlineBar";
            go.transform.SetParent(_slab, false);
            go.transform.localPosition = centre;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            if (m) r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _slabOutline.Add(go);
        }
        foreach (float y in new[] { 0f, h })
        {
            foreach (float z in new[] { -hz, hz }) Bar(new Vector3(0, y, z), new Vector3(sz.x, t, t));   // along the length
            foreach (float x in new[] { -hx, hx }) Bar(new Vector3(x, y, 0), new Vector3(t, t, sz.z));   // along the width
        }
        foreach (float x in new[] { -hx, hx })
            foreach (float z in new[] { -hz, hz }) Bar(new Vector3(x, h * 0.5f, z), new Vector3(t, h, t)); // upright corners
    }

    readonly List<Renderer> _hiddenClutter = new List<Renderer>();

    /// <summary>Hides the spare apparatus (pin cushion, pencil, ruler, protractor) so it can't block the eye-level view.</summary>
    void HideClutter(bool hide)
    {
        if (hide)
        {
            foreach (var t in new[] { _pinTray, _pencil, _ruler, _protractor })
            {
                if (!t) continue;
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                    if (r.enabled) { r.enabled = false; _hiddenClutter.Add(r); }
            }
        }
        else
        {
            foreach (var r in _hiddenClutter) if (r) r.enabled = true;
            _hiddenClutter.Clear();
        }
    }

    void ClearRefractedImages()
    {
        SetSlabClear(false);
        HideClutter(false);
        _ui.HideFocusRing();
        foreach (var g in _eyeParts) if (g) Destroy(g);
        _eyeParts.Clear();
        foreach (var r in _hiddenPinParts) if (r) r.enabled = true;
        _hiddenPinParts.Clear();
    }

    void DropRSEye(int k, Vector2 p)
    {
        bool onPaper = Mathf.Abs(p.x) < 0.145f && p.y > -0.103f;
        if (!onPaper || p.y > CD_y - 0.01f)
        {
            Hint("Keep the pin on the paper, below the line CD.");
            p.x = Mathf.Clamp(p.x, -0.14f, 0.14f);
            p.y = Mathf.Clamp(p.y, -0.10f, CD_y - 0.011f);
        }
        _pins[k].SetPositionAndRotation(W(p), PaperRot());
    }

    static float PerpDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 d = (b - a).normalized;
        Vector2 v = p - a;
        return Mathf.Abs(v.x * d.y - v.y * d.x);
    }

    void FinishEyeView()
    {
        _R = P(_pins[2].position);
        _S = P(_pins[3].position);
        // R = nearer to CD, S = further away
        if (_R.y < _S.y) { var tmp = _pins[2]; _pins[2] = _pins[3]; _pins[3] = tmp; var tp = _R; _R = _S; _S = tp; }
        _cur.rs = Vector2.Distance(_R, _S);
        if (_cur.rs < 0.02f) { Hint("R and S are too close together. Drag one of them UP (further away) or DOWN (closer) to spread them about 5 cm apart."); return; }

        float toTrue = Mathf.Max(PerpDist(_R, _Yideal, _Yideal + _emDir), PerpDist(_S, _Yideal, _Yideal + _emDir));
        Vector2 realMid = _X + _incOut * ((_pinS[0] + _pinS[1]) * 0.5f);
        float toTops = Mathf.Max(PerpDist(_R, _eye2, realMid), PerpDist(_S, _eye2, realMid));
        if (toTrue > 0.005f && _eyeChecks < 2)
        {
            _eyeChecks++;
            if (toTops < 0.008f)
                Hint("You've lined up with the TOPS of P and Q above the slab. Line up with their bottoms seen THROUGH the glass.");
            else
                Hint("Not quite in line yet. Each pin should hide the one behind it, seen through the glass.");
            if (_eyeChecks >= 2) _ui.SetNav(false, true, "Continue anyway");
            return;
        }
        _ui.HideLabel();
        _ui.SetCompact(false);
        if (_imageMarker) Destroy(_imageMarker);

        _stage = Stage.Busy;
        _ui.SetNav(false, false);
        StartCoroutine(Routine());
        IEnumerator Routine()
        {
            ClearRefractedImages();
            yield return ToTopView();
            GoRemoveItems();
        }
    }

    // ============================================================ step 8: remove, emergent and refracted rays

    void GoRemoveItems()
    {
        _stage = Stage.RemoveItems;
        _slabRemoved = false;
        _pinRemoved = new bool[4];
        Set(8, "Draw the refracted ray XY" + ReadingTag, "Tap the <b>slab</b> and each of the <b>four pins</b> to remove them. Each pin leaves a small hole in the paper.",
            PracticalUI.TipKind.Tip, _cur.rs < 0.045f ? $"R and S were only {_cur.rs * 100f:0.0} cm apart, which may add error." : "The pin pricks mark where the light travelled.");
        _ui.SetNav(false, false);
        GlowOnly("slab");
    }

    void TapRemove(Vector2 screen)
    {
        string[] names = { "P", "Q", "R", "S" };
        int k = PickPin(screen, 0, 3);
        if (k >= 0 && !_pinRemoved[k])
        {
            _pinRemoved[k] = true;
            Vector2 hp = P(_pins[k].position);
            _draw.Dot(W(hp), true);
            Vector2 side = (k < 2 ? new Vector2(-_incOut.y, _incOut.x) : new Vector2(_emDir.y, -_emDir.x)) * 0.009f;
            _readingLabels.Add(_draw.Label(names[k], W(hp + side), 0.06f));
            StartCoroutine(Home(_pins[k], 0.5f));
        }
        else if (!_slabRemoved && ScreenDist(_slab.position + Vector3.up * 0.01f, screen) < Px * 2.5f)
        {
            _slabRemoved = true;
            GlowOnly();
            StartCoroutine(Home(_slab, 0.6f));
        }
        else return;

        int left = _slabRemoved ? 0 : 1;
        foreach (bool r in _pinRemoved) if (!r) left++;
        if (left > 0) { _ui.SetTip(PracticalUI.TipKind.Tip, $"{left} more to remove."); return; }

        _stage = Stage.Busy;
        StartCoroutine(Routine());
        IEnumerator Routine()
        {
            yield return new WaitForSeconds(0.6f);
            Vector2 d = (_R - _S).normalized;                    // from S towards the slab
            float t = (CD_y - _S.y) / d.y;
            _Yp = _S + d * t;
            _stage = Stage.DrawEmergent;
            Set(8, "Draw the refracted ray XY" + ReadingTag, "Join S and R: drag from S through R until the line meets CD. Where it meets CD is the point Y.",
                PracticalUI.TipKind.Tip, "This line is the emergent ray, the light coming out of the slab.");
            StartLine(_S, d, t, _ =>
            {
                _draw.Arrow(W(_R + (_S - _R) * 0.5f), W(_S) - W(_R));
                _draw.Dot(W(_Yp));
                _readingLabels.Add(_draw.Label("Y", W(_Yp + new Vector2(0.008f, 0.006f))));
                GoDrawRefracted();
            });
        }
    }

    void GoDrawRefracted()
    {
        _stage = Stage.DrawRefracted;
        Vector2 d = _Yp - _X;
        Set(8, "Draw the refracted ray XY" + ReadingTag, "Now join X and Y: drag from X to Y. XY is the refracted ray inside the glass.",
            PracticalUI.TipKind.Tip, "Notice how the ray bends towards the normal as it enters the glass.");
        StartLine(_X, d, d.magnitude, _ =>
        {
            _draw.Arrow(W(_X + d * 0.6f), W(_Yp) - W(_X));
            GoMeasure();
        });
    }

    // ============================================================ step 9: measure r

    void GoMeasure()
    {
        _stage = Stage.Busy;
        _wrongTries = 0;
        _cur.rTrue = AngleFromNormal(_Yp - _X, false);
        Set(9, "Measure angle <i>r</i>" + ReadingTag, "Read where the refracted ray XY crosses the protractor's scale, then work out its angle from the normal XN′.",
            PracticalUI.TipKind.Tip, "The normal is at 90° on the protractor. Angle <i>r</i> is how far XY is from it.");
        StartCoroutine(Routine());
        IEnumerator Routine()
        {
            yield return PlaceProtractorAt(_X, false);
            yield return ProtractorCloseUp(_X, false);
            _stage = Stage.MeasureR;
            _ui.SetNav(false, true, "Enter angle <i>r</i>");
        }
    }

    void AskAngle()
    {
        _ui.ShowAngleInput("Angle of refraction", "Enter angle r: the angle between the refracted ray XY and the normal XN′.", 0, OnAngleEntered);
    }

    void OnAngleEntered(int e)
    {
        float r = _cur.rTrue;
        if (Mathf.Abs(e - r) <= 1.01f)
        {
            _cur.rEntered = e;
            StartCoroutine(Routine());
            return;
        }
        _wrongTries++;
        if (Mathf.Abs(e - (90 - r)) <= 1.01f)
            Hint("That's the angle from AB (the surface). Angle <i>r</i> is measured from the NORMAL. Try again.");
        else if (Mathf.Abs(e - (90 + r)) <= 1.01f)
            Hint("That's the scale reading itself. The normal is at 90°, so angle <i>r</i> = reading − 90. Try again.");
        else if (_wrongTries >= 3)
            Hint($"Look closely: XY crosses the outer scale at about {Mathf.RoundToInt(90 + r)}. So angle <i>r</i> = {Mathf.RoundToInt(90 + r)} − 90.");
        else
            Hint("Not quite. Read the scale again carefully where XY crosses it.");
        _ui.SetNav(false, true, "Enter angle <i>r</i>");

        IEnumerator Routine()
        {
            _stage = Stage.Busy;
            _ui.SetNav(false, false);
            yield return Home(_protractor);
            yield return ToTopView();
            GoCalcN();
        }
    }

    // ============================================================ step 10: refractive index

    float SinDeg(float deg) => Mathf.Sin(deg * Mathf.Deg2Rad);

    void GoCalcN()
    {
        _stage = Stage.CalcN;
        _wrongTries = 0;
        float si = SinDeg(_cur.i), sr = SinDeg(_cur.rEntered);
        Set(10, "Find the refractive index" + ReadingTag,
            $"sin {_cur.i}° = <b>{si:0.000}</b>     sin {_cur.rEntered}° = <b>{sr:0.000}</b>\nWork out n = sin <i>i</i> ÷ sin <i>r</i>, to 2 decimal places.",
            PracticalUI.TipKind.Science, "Snell’s law: n = sin i / sin r. It should come out about the same for every angle.");
        _ui.SetNav(false, true, "Enter n");
    }

    void AskN()
    {
        float si = SinDeg(_cur.i), sr = SinDeg(_cur.rEntered);
        _ui.ShowNumberInput("Refractive index", $"n = sin <i>i</i> ÷ sin <i>r</i> = {si:0.000} ÷ {sr:0.000}", OnNEntered);
    }

    void OnNEntered(float v)
    {
        float n = SinDeg(_cur.i) / SinDeg(_cur.rEntered);
        if (Mathf.Abs(v - n) <= 0.02f)
        {
            _cur.nEntered = v;
            _ui.ShowInfo("Observation table", TableText(false), _readingIndex + 1 < anglesOfIncidence.Length ? "Next reading" : "Find the mean", () =>
            {
                if (_readingIndex + 1 < anglesOfIncidence.Length) StartReading(_readingIndex + 1);
                else GoMean();
            });
            return;
        }
        _wrongTries++;
        if (Mathf.Abs(v - 1f / n) <= 0.02f) Hint("You divided the wrong way round. n = sin i ÷ sin r, so the bigger sine goes on top.");
        else if (_wrongTries >= 2) Hint($"Check your division: {SinDeg(_cur.i):0.000} ÷ {SinDeg(_cur.rEntered):0.000} = {n:0.00}.");
        else Hint("Not quite. Divide sin i by sin r again carefully.");
    }

    void GoMean()
    {
        _stage = Stage.Busy;
        _wrongTries = 0;
        Set(10, "Mean refractive index", "Add your three values of n and divide by 3 to find the mean refractive index.",
            PracticalUI.TipKind.Science, "Taking the mean of several readings reduces the effect of random errors.");
        AskMean();
    }

    void AskMean()
    {
        string vals = "";
        foreach (var r in _readings) vals += (vals.Length > 0 ? " + " : "") + r.nEntered.ToString("0.00");
        _ui.ShowNumberInput("Mean refractive index", $"Mean n = ({vals}) ÷ {_readings.Count}", OnMeanEntered);
    }

    float MeanN()
    {
        float sum = 0f;
        foreach (var r in _readings) sum += r.nEntered;
        return sum / Mathf.Max(1, _readings.Count);
    }

    void OnMeanEntered(float v)
    {
        float m = MeanN();
        if (Mathf.Abs(v - m) <= 0.02f) { GoResults(v); return; }
        _wrongTries++;
        Hint(_wrongTries >= 2 ? $"Check your sum: the mean is {m:0.00}." : "Not quite. Add the three values and divide by 3 again.");
        AskMean();
    }

    // ============================================================ results

    string TableText(bool withNotes)
    {
        string t = "<b><pos=0%>No.<pos=10%>Angle <i>i</i><pos=28%>Angle <i>r</i><pos=46%>sin <i>i</i><pos=62%>sin <i>r</i><pos=80%>n = sin <i>i</i> / sin <i>r</i></b>\n";
        for (int k = 0; k < _readings.Count; k++)
        {
            var r = _readings[k];
            if (r.rEntered == 0) continue;
            string n = r.nEntered > 0f ? r.nEntered.ToString("0.00") : "–";
            t += $"<pos=0%>{k + 1}<pos=10%>{r.i}°<pos=28%>{r.rEntered}°<pos=46%>{SinDeg(r.i):0.000}<pos=62%>{SinDeg(r.rEntered):0.000}<pos=80%>{n}\n";
        }
        if (!withNotes) return t;

        t += "\n<b>Why your values of n may differ slightly:</b>\n";
        bool any = false;
        for (int k = 0; k < _readings.Count; k++)
        {
            var r = _readings[k];
            var notes = new List<string>();
            if (Mathf.Abs(r.rTrue - r.rIdeal) >= 0.75f) notes.Add("R and S were not exactly in line with P and Q seen through the glass");
            if (r.pq < 0.045f) notes.Add($"P and Q were only {r.pq * 100f:0.0} cm apart");
            if (r.rs < 0.045f) notes.Add($"R and S were only {r.rs * 100f:0.0} cm apart");
            if (notes.Count == 0) continue;
            any = true;
            t += $"•  Reading {k + 1}: " + string.Join("; ", notes) + ".\n";
        }
        if (!any) t += "•  Your readings were very accurate. Small differences come from the thickness of pencil lines and pins, and from reading the protractor to the nearest degree.\n";
        return t;
    }

    void GoResults(float mean)
    {
        _stage = Stage.Done;
        Set(10, "Result",
            $"<b>Mean refractive index of glass = {mean:0.00}</b>. The value of sin <i>i</i> / sin <i>r</i> stayed nearly constant for every angle, and all the rays lie on the same sheet. <b>Both laws of refraction are verified.</b>",
            PracticalUI.TipKind.Science, "Ordinary glass has a refractive index of about 1.5.");
        _ui.ShowInfo("Observations and result",
            TableText(true) + $"\n<b>Mean refractive index = {mean:0.00}</b>\n<b>Result:</b> sin <i>i</i> / sin <i>r</i> is constant, so the laws of refraction are verified.",
            "Viva questions", StartViva);
    }

    void StartViva()
    {
        _quizIndex = 0; _score = 0;
        if (viva == null || viva.Length == 0) { _ui.ShowResults(0, 0, Restart, EndPractical); return; }
        Ask();
        void Ask()
        {
            var q = viva[_quizIndex];
            _ui.ShowQuiz(_quizIndex, viva.Length, q.question, q.options, chosen =>
            {
                bool ok = chosen == q.correctIndex;
                if (ok) _score++;
                _ui.ShowQuizFeedback(ok, q.correctIndex, chosen, q.explanation, () =>
                {
                    _quizIndex++;
                    if (_quizIndex < viva.Length) Ask();
                    else _ui.ShowResults(_score, viva.Length, Restart, EndPractical);
                });
            });
        }
    }

    // ============================================================ Next button

    void OnNext()
    {
        switch (_stage)
        {
            case Stage.Identify: if (_found.Count >= _idItems.Count) GoFixPaper(); break;
            case Stage.PlacePQ: if (_pinPlaced[0] && _pinPlaced[1]) GoPlaceRS(); break;
            case Stage.PlaceRS: if (_pinPlaced[2] && _pinPlaced[3]) GoEyeView(); break;
            case Stage.EyeView: FinishEyeView(); break;
            case Stage.MeasureR: AskAngle(); break;
            case Stage.CalcN: AskN(); break;
            case Stage.Done: GoResults(MeanN()); break;
        }
    }

    // ============================================================ restart / end

    void Restart()
    {
        Time.timeScale = 1f;
        s_skipIntro = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void EndPractical()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(string.IsNullOrEmpty(exitSceneName) ? SceneManager.GetActiveScene().name : exitSceneName);
    }
}