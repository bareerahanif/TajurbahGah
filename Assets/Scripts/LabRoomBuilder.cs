using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Builds a school science lab around your practical bench, in code:
/// tiled floor, walls with a coloured lower band, ceiling with light panels, a big bright window,
/// a whiteboard with a ray diagram, a colourful wall chart, a clock, side benches with cabinets and a sink,
/// shelves with bottles, glassware with coloured liquids, and a plant.
///
/// The room never darkens the bench: walls and ceiling don't cast shadows, so the sunlight still reaches it.
///
/// How to use (in each practical scene):
///   1. Create an empty GameObject named "LabRoom" and add this component.
///   2. Drag your bench (e.g. "cabinet") into "Bench" (it is also found by that name automatically).
///   3. Click the three dots on the component > "Build lab room".
///   4. Optional: three dots > "Save as prefab", then drop the prefab into the other scenes.
/// </summary>
public class LabRoomBuilder : MonoBehaviour
{
    [Header("Placement")]
    [Tooltip("Your practical bench. The room is built around it, with its floor at the bench's feet.")]
    public Transform bench;
    [Tooltip("Distance from the bench to the back wall (the wall you face), in metres")]
    public float backWallDistance = 3.0f;
    [Tooltip("Distance from the bench to the wall behind the camera, in metres")]
    public float frontWallDistance = 6.0f;
    public float roomWidth = 10f;
    public float roomHeight = 3.2f;
    [Tooltip("Turn the whole room if the whiteboard ends up behind the camera (try 180, 90 or -90)")]
    public float roomYaw = 0f;

    [Header("Colours")]
    public Color wallColor = new Color32(231, 234, 227, 255);
    public Color lowerBandColor = new Color32(111, 143, 138, 255);
    public Color floorColorA = new Color32(214, 211, 202, 255);
    public Color floorColorB = new Color32(196, 192, 182, 255);
    public Color benchTopColor = new Color32(47, 58, 58, 255);
    public Color cabinetColor = new Color32(210, 196, 170, 255);

    readonly List<Object> _generated = new List<Object>();
    Transform _root;

    // ================================================================== build

    [ContextMenu("Build lab room")]
    public void Build()
    {
        Clear();
        _generated.Clear();

        if (!bench) { var b = GameObject.Find("cabinet"); if (b) bench = b.transform; }
        Vector3 origin = transform.position;
        if (bench)
        {
            bool any = false; Bounds bb = new Bounds();
            foreach (var r in bench.GetComponentsInChildren<Renderer>())
            {
                if (!any) { bb = r.bounds; any = true; } else bb.Encapsulate(r.bounds);
            }
            if (any) origin = new Vector3(bb.center.x, bb.min.y, bb.center.z);
        }
        transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, roomYaw, 0f));
        _root = transform;

        float W = roomWidth, H = roomHeight, zb = backWallDistance, zf = -frontWallDistance;
        float zc = (zb + zf) * 0.5f, D = zb - zf, hw = W * 0.5f;

        // ---------------- shell ----------------
        var floorMat = Mat(Color.white, 0.35f, 0f, false, TileTexture(), new Vector2(W / 0.6f, D / 0.6f));
        Box("Floor", new Vector3(W, 0.04f, D), new Vector3(0, -0.02f, zc), floorMat);
        var wallMat = Mat(wallColor, 0.15f, 0f);
        Box("Ceiling", new Vector3(W, 0.06f, D), new Vector3(0, H + 0.03f, zc), Mat(new Color32(244, 244, 240, 255), 0.1f, 0f));
        Box("WallBack", new Vector3(W, H, 0.12f), new Vector3(0, H * 0.5f, zb + 0.06f), wallMat);
        Box("WallFront", new Vector3(W, H, 0.12f), new Vector3(0, H * 0.5f, zf - 0.06f), wallMat);
        Box("WallLeft", new Vector3(0.12f, H, D), new Vector3(-hw - 0.06f, H * 0.5f, zc), wallMat);
        Box("WallRight", new Vector3(0.12f, H, D), new Vector3(hw + 0.06f, H * 0.5f, zc), wallMat);

        // lower coloured band and skirting on every wall
        var bandMat = Mat(lowerBandColor, 0.25f, 0f);
        var skirtMat = Mat(new Color32(70, 82, 82, 255), 0.3f, 0f);
        Box("BandBack", new Vector3(W, 1.0f, 0.02f), new Vector3(0, 0.5f, zb - 0.01f), bandMat);
        Box("BandFront", new Vector3(W, 1.0f, 0.02f), new Vector3(0, 0.5f, zf + 0.01f), bandMat);
        Box("BandLeft", new Vector3(0.02f, 1.0f, D), new Vector3(-hw + 0.01f, 0.5f, zc), bandMat);
        Box("BandRight", new Vector3(0.02f, 1.0f, D), new Vector3(hw - 0.01f, 0.5f, zc), bandMat);
        Box("StripeBack", new Vector3(W, 0.04f, 0.025f), new Vector3(0, 1.0f, zb - 0.012f), skirtMat);
        Box("StripeLeft", new Vector3(0.025f, 0.04f, D), new Vector3(-hw + 0.012f, 1.0f, zc), skirtMat);
        Box("StripeRight", new Vector3(0.025f, 0.04f, D), new Vector3(hw - 0.012f, 1.0f, zc), skirtMat);

        // ceiling light panels
        var lightMat = Mat(new Color(0.98f, 0.98f, 0.95f), 0.2f, 0f, false, null, Vector2.one, new Color(1f, 1f, 0.95f) * 1.4f);
        for (int ix = -1; ix <= 1; ix++)
            for (int iz = 0; iz < 3; iz++)
                Box("CeilingLight", new Vector3(1.2f, 0.03f, 0.6f), new Vector3(ix * 3f, H - 0.01f, zb - 1.2f - iz * 2.6f), lightMat);

        // ---------------- window (left wall) ----------------
        BuildWindow(new Vector3(-hw + 0.02f, 1.75f, 0.2f), 3.0f, 1.5f);

        // ---------------- back wall: whiteboard, chart, clock ----------------
        BuildWhiteboard(new Vector3(-0.9f, 1.65f, zb - 0.03f), 2.6f, 1.25f);
        BuildChart(new Vector3(2.0f, 1.75f, zb - 0.02f), 1.6f, 1.0f);
        BuildClock(new Vector3(2.0f, 2.65f, zb - 0.04f), 0.18f);

        // ---------------- side benches ----------------
        BuildSideBench(new Vector3(-hw + 0.38f, 0f, zb - 2.6f), 4.2f, true, false);   // under the window
        BuildSideBench(new Vector3(hw - 0.38f, 0f, zb - 2.6f), 4.2f, false, true);    // with the sink
        BuildShelves(new Vector3(hw - 0.15f, 0f, zb - 2.6f), 3.2f);
        BuildPlant(new Vector3(-hw + 0.45f, 0f, zb - 0.45f));
        BuildDoor(new Vector3(hw - 1.4f, 0f, zf + 0.03f));

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true)) if (t != transform) t.gameObject.isStatic = true;
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
        Debug.Log("[LabRoom] Lab room built.");
    }

    [ContextMenu("Clear lab room")]
    public void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var c = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
        }
    }

    // ================================================================== pieces

    void BuildWindow(Vector3 centre, float width, float height)
    {
        var g = Group("Window");
        var frameMat = Mat(new Color32(236, 236, 232, 255), 0.4f, 0.1f);
        var skyMat = Mat(Color.white, 0.6f, 0f, false, SkyTexture(), Vector2.one, new Color(0.75f, 0.85f, 0.95f) * 1.1f);
        // glass (bright sky) slightly inside the wall face
        Box("Sky", new Vector3(0.01f, height, width), centre + new Vector3(0.005f, 0, 0), skyMat, g);
        float t = 0.06f;
        Box("FrameTop", new Vector3(0.06f, t, width + t), centre + new Vector3(0.03f, height * 0.5f, 0), frameMat, g);
        Box("FrameBottom", new Vector3(0.06f, t, width + t), centre + new Vector3(0.03f, -height * 0.5f, 0), frameMat, g);
        Box("FrameLeft", new Vector3(0.06f, height, t), centre + new Vector3(0.03f, 0, -width * 0.5f), frameMat, g);
        Box("FrameRight", new Vector3(0.06f, height, t), centre + new Vector3(0.03f, 0, width * 0.5f), frameMat, g);
        for (int i = 1; i < 3; i++)
            Box("Mullion", new Vector3(0.04f, height, 0.04f), centre + new Vector3(0.03f, 0, -width * 0.5f + width * i / 3f), frameMat, g);
        Box("Transom", new Vector3(0.04f, 0.04f, width), centre + new Vector3(0.03f, height * 0.18f, 0), frameMat, g);
        Box("Sill", new Vector3(0.18f, 0.04f, width + 0.2f), centre + new Vector3(0.09f, -height * 0.5f - 0.04f, 0), frameMat, g);
    }

    void BuildWhiteboard(Vector3 centre, float width, float height)
    {
        var g = Group("Whiteboard");
        var frame = Mat(new Color32(190, 194, 198, 255), 0.7f, 0.8f);
        Box("Board", new Vector3(width, height, 0.02f), centre, Mat(Color.white, 0.75f, 0f, false, WhiteboardTexture(), Vector2.one), g);
        Box("FrameTop", new Vector3(width + 0.06f, 0.04f, 0.04f), centre + new Vector3(0, height * 0.5f, -0.005f), frame, g);
        Box("FrameBottom", new Vector3(width + 0.06f, 0.04f, 0.04f), centre + new Vector3(0, -height * 0.5f, -0.005f), frame, g);
        Box("FrameLeft", new Vector3(0.04f, height, 0.04f), centre + new Vector3(-width * 0.5f, 0, -0.005f), frame, g);
        Box("FrameRight", new Vector3(0.04f, height, 0.04f), centre + new Vector3(width * 0.5f, 0, -0.005f), frame, g);
        Box("Tray", new Vector3(width * 0.6f, 0.03f, 0.08f), centre + new Vector3(0, -height * 0.5f - 0.03f, -0.04f), frame, g);
        // marker pens on the tray
        Color[] pens = { new Color32(40, 80, 200, 255), new Color32(210, 50, 50, 255), new Color32(40, 40, 40, 255) };
        for (int i = 0; i < 3; i++)
        {
            var pen = Cylinder("Marker", 0.009f, 0.13f, centre + new Vector3(-0.2f + i * 0.17f, -height * 0.5f - 0.005f, -0.045f), Mat(pens[i], 0.5f, 0f), g);
            pen.transform.localRotation = Quaternion.Euler(0, 0, 90);
        }
    }

    void BuildChart(Vector3 centre, float width, float height)
    {
        var g = Group("WallChart");
        Box("Chart", new Vector3(width, height, 0.01f), centre, Mat(Color.white, 0.3f, 0f, false, ChartTexture(), Vector2.one), g);
    }

    void BuildClock(Vector3 centre, float radius)
    {
        var g = Group("Clock");
        var face = Cylinder("Face", radius, 0.03f, centre, Mat(new Color32(248, 248, 244, 255), 0.4f, 0f), g);
        face.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var rim = Cylinder("Rim", radius * 1.08f, 0.025f, centre + new Vector3(0, 0, 0.006f), Mat(new Color32(50, 60, 70, 255), 0.5f, 0.3f), g);
        rim.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var handMat = Mat(new Color32(30, 30, 35, 255), 0.3f, 0f);
        var hour = Box("HourHand", new Vector3(0.012f, radius * 0.5f, 0.005f), centre + new Vector3(0, 0, -0.02f), handMat, g);
        hour.transform.localRotation = Quaternion.Euler(0, 0, -60);
        hour.transform.localPosition += hour.transform.localRotation * new Vector3(0, radius * 0.25f, 0);
        var minute = Box("MinuteHand", new Vector3(0.008f, radius * 0.8f, 0.005f), centre + new Vector3(0, 0, -0.022f), handMat, g);
        minute.transform.localRotation = Quaternion.Euler(0, 0, 150);
        minute.transform.localPosition += minute.transform.localRotation * new Vector3(0, radius * 0.4f, 0);
        for (int i = 0; i < 12; i++)
        {
            var tick = Box("Tick", new Vector3(0.008f, 0.025f, 0.004f), centre + new Vector3(0, 0, -0.017f), handMat, g);
            tick.transform.localRotation = Quaternion.Euler(0, 0, i * 30f);
            tick.transform.localPosition += tick.transform.localRotation * new Vector3(0, radius * 0.82f, 0);
        }
    }

    void BuildSideBench(Vector3 centre, float length, bool leftWall, bool withSink)
    {
        var g = Group(leftWall ? "SideBenchLeft" : "SideBenchRight");
        float depth = 0.7f, h = 0.9f;
        var cab = Mat(cabinetColor, 0.35f, 0f);
        var seam = Mat(new Color32(120, 110, 95, 255), 0.3f, 0f);
        var handle = Mat(new Color32(180, 184, 188, 255), 0.8f, 0.9f);
        var top = Mat(benchTopColor, 0.55f, 0f);
        float face = leftWall ? 1f : -1f;                     // the side facing the room

        Box("Cabinets", new Vector3(depth - 0.05f, h - 0.1f, length), centre + new Vector3(-face * 0.025f, (h - 0.1f) * 0.5f + 0.06f, 0), cab, g);
        Box("Plinth", new Vector3(depth - 0.12f, 0.06f, length), centre + new Vector3(-face * 0.06f, 0.03f, 0), seam, g);
        Box("Top", new Vector3(depth + 0.03f, 0.04f, length + 0.04f), centre + new Vector3(0, h + 0.02f, 0), top, g);
        int doors = Mathf.Max(2, Mathf.RoundToInt(length / 0.6f));
        float doorW = length / doors;
        for (int i = 0; i <= doors; i++)
            Box("Seam", new Vector3(0.012f, h - 0.14f, 0.012f), centre + new Vector3(face * (depth * 0.5f - 0.02f), (h - 0.1f) * 0.5f + 0.06f, -length * 0.5f + i * doorW), seam, g);
        Box("DrawerLine", new Vector3(0.012f, 0.012f, length), centre + new Vector3(face * (depth * 0.5f - 0.02f), h - 0.17f, 0), seam, g);
        for (int i = 0; i < doors; i++)
        {
            float z = -length * 0.5f + (i + 0.5f) * doorW;
            Box("Handle", new Vector3(0.02f, 0.02f, 0.12f), centre + new Vector3(face * (depth * 0.5f), h - 0.1f, z), handle, g);
        }

        // things on the bench
        float y = h + 0.04f;
        float x = centre.x + face * 0.08f;
        if (withSink)
        {
            Vector3 sc = new Vector3(centre.x, y, centre.z + length * 0.28f);
            Box("SinkBasin", new Vector3(0.42f, 0.012f, 0.55f), sc + new Vector3(0, 0.002f, 0), Mat(new Color32(160, 166, 170, 255), 0.85f, 0.9f), g);
            Box("SinkInner", new Vector3(0.36f, 0.006f, 0.48f), sc + new Vector3(0, 0.006f, 0), Mat(new Color32(70, 75, 80, 255), 0.7f, 0.6f), g);
            var tapMat = Mat(new Color32(200, 204, 208, 255), 0.9f, 1f);
            Cylinder("TapPost", 0.015f, 0.32f, sc + new Vector3(-face * 0.25f, 0.16f, 0), tapMat, g);
            var spout = Cylinder("TapSpout", 0.012f, 0.2f, sc + new Vector3(-face * 0.16f, 0.31f, 0), tapMat, g);
            spout.transform.localRotation = Quaternion.Euler(0, 0, 90);
            BuildGlassware(g, new Vector3(x, y, centre.z - length * 0.15f), face, 1);
        }
        else
        {
            BuildGlassware(g, new Vector3(x, y, centre.z + length * 0.2f), face, 2);
            BuildTubeRack(g, new Vector3(x, y, centre.z - length * 0.25f));
            BuildBottles(g, new Vector3(centre.x - face * 0.12f, y, centre.z - length * 0.05f), 4, 0.11f);
        }
    }

    void BuildShelves(Vector3 wallPoint, float length)
    {
        var g = Group("Shelves");
        var wood = Mat(new Color32(176, 132, 88, 255), 0.35f, 0f, false, WoodTexture(), new Vector2(4, 1));
        foreach (float y in new[] { 1.45f, 1.9f })
        {
            Box("Shelf", new Vector3(0.26f, 0.03f, length), new Vector3(wallPoint.x - 0.13f, y, wallPoint.z), wood, g);
            BuildBottles(g, new Vector3(wallPoint.x - 0.13f, y + 0.015f, wallPoint.z - length * 0.4f), 9, length * 0.8f / 8f);
        }
    }

    void BuildBottles(Transform parent, Vector3 start, int count, float spacing)
    {
        Color[] glass = { new Color32(120, 70, 30, 200), new Color32(230, 240, 240, 110), new Color32(40, 90, 160, 190), new Color32(120, 70, 30, 200), new Color32(60, 130, 80, 170) };
        Color[] liquid = { new Color32(200, 120, 40, 255), new Color32(80, 160, 230, 255), new Color32(230, 230, 120, 255), new Color32(160, 60, 160, 255), new Color32(90, 190, 120, 255) };
        var cap = Mat(new Color32(35, 35, 40, 255), 0.4f, 0f);
        var label = Mat(new Color32(245, 243, 235, 255), 0.2f, 0f);
        for (int i = 0; i < count; i++)
        {
            float h = 0.16f + (i * 37 % 5) * 0.015f, r = 0.032f + (i * 13 % 3) * 0.006f;
            Vector3 p = start + new Vector3(0, 0, i * spacing);
            int k = i % glass.Length;
            Cylinder("Liquid", r * 0.9f, h * 0.6f, p + new Vector3(0, h * 0.3f + 0.003f, 0), Mat(liquid[k], 0.5f, 0f), parent);
            Cylinder("Bottle", r, h, p + new Vector3(0, h * 0.5f, 0), Mat(glass[k], 0.92f, 0f, true), parent);
            Cylinder("Neck", r * 0.45f, 0.03f, p + new Vector3(0, h + 0.015f, 0), Mat(glass[k], 0.92f, 0f, true), parent);
            Cylinder("Cap", r * 0.5f, 0.022f, p + new Vector3(0, h + 0.04f, 0), cap, parent);
            Cylinder("Label", r * 1.01f, h * 0.3f, p + new Vector3(0, h * 0.5f, 0), label, parent);
        }
    }

    void BuildGlassware(Transform parent, Vector3 at, float face, int variant)
    {
        var glass = Mat(new Color(0.85f, 0.95f, 0.97f, 0.22f), 0.95f, 0f, true);
        Color[] liquids = { new Color32(70, 150, 230, 210), new Color32(230, 90, 120, 210), new Color32(120, 200, 110, 210), new Color32(240, 190, 60, 210) };
        // beakers
        for (int i = 0; i < 3; i++)
        {
            float r = 0.045f + i * 0.012f, h = 0.11f + i * 0.025f;
            Vector3 p = at + new Vector3(face * (i % 2) * 0.12f, 0, i * 0.17f);
            Cylinder("Beaker", r, h, p + new Vector3(0, h * 0.5f, 0), glass, parent, false);
            Cylinder("BeakerLiquid", r * 0.93f, h * 0.45f, p + new Vector3(0, h * 0.225f + 0.002f, 0), Mat(liquids[(i + variant) % liquids.Length], 0.8f, 0f, true), parent);
        }
        // conical flasks
        for (int i = 0; i < 2; i++)
        {
            Vector3 p = at + new Vector3(face * 0.06f, 0, 0.55f + i * 0.2f);
            float h = 0.13f + i * 0.02f;
            Frustum("Flask", 0.065f, 0.018f, h, p, glass, parent);
            Cylinder("FlaskNeck", 0.018f, 0.06f, p + new Vector3(0, h + 0.03f, 0), glass, parent, false);
            Frustum("FlaskLiquid", 0.06f, 0.035f, h * 0.45f, p + new Vector3(0, 0.002f, 0), Mat(liquids[(i + variant + 2) % liquids.Length], 0.8f, 0f, true), parent);
        }
    }

    void BuildTubeRack(Transform parent, Vector3 at)
    {
        var wood = Mat(new Color32(176, 132, 88, 255), 0.35f, 0f);
        Box("RackBase", new Vector3(0.1f, 0.015f, 0.3f), at + new Vector3(0, 0.0075f, 0), wood, parent);
        Box("RackTop", new Vector3(0.1f, 0.015f, 0.3f), at + new Vector3(0, 0.08f, 0), wood, parent);
        Box("RackEndA", new Vector3(0.1f, 0.08f, 0.015f), at + new Vector3(0, 0.04f, -0.15f), wood, parent);
        Box("RackEndB", new Vector3(0.1f, 0.08f, 0.015f), at + new Vector3(0, 0.04f, 0.15f), wood, parent);
        var glass = Mat(new Color(0.85f, 0.95f, 0.97f, 0.25f), 0.95f, 0f, true);
        Color[] liq = { new Color32(70, 150, 230, 220), new Color32(230, 90, 120, 220), new Color32(240, 190, 60, 220), new Color32(120, 200, 110, 220), new Color32(160, 90, 200, 220) };
        for (int i = 0; i < 5; i++)
        {
            Vector3 p = at + new Vector3(0, 0.07f, -0.11f + i * 0.055f);
            Cylinder("TestTube", 0.009f, 0.15f, p, glass, parent, false);
            Cylinder("TubeLiquid", 0.0082f, 0.05f, p + new Vector3(0, -0.045f, 0), Mat(liq[i], 0.8f, 0f, true), parent);
        }
    }

    void BuildPlant(Vector3 at)
    {
        var g = Group("Plant");
        Frustum("Pot", 0.13f, 0.17f, 0.32f, at, Mat(new Color32(196, 110, 70, 255), 0.3f, 0f), g);
        var leaf = Mat(new Color32(70, 140, 80, 255), 0.35f, 0f);
        var leafDark = Mat(new Color32(50, 110, 65, 255), 0.35f, 0f);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            Sphere("Leaves", 0.22f - (i % 2) * 0.04f, at + new Vector3(Mathf.Cos(a) * 0.1f, 0.48f + (i % 3) * 0.08f, Mathf.Sin(a) * 0.1f), i % 2 == 0 ? leaf : leafDark, g);
        }
        Sphere("LeavesTop", 0.24f, at + new Vector3(0, 0.66f, 0), leaf, g);
    }

    void BuildDoor(Vector3 at)
    {
        var g = Group("Door");
        Box("Door", new Vector3(1.0f, 2.1f, 0.05f), at + new Vector3(0, 1.05f, 0), Mat(new Color32(150, 110, 75, 255), 0.35f, 0f, false, WoodTexture(), new Vector2(1, 3)), g);
        Box("DoorFrame", new Vector3(1.12f, 2.16f, 0.03f), at + new Vector3(0, 1.08f, 0.015f), Mat(new Color32(236, 236, 232, 255), 0.4f, 0f), g);
        Cylinder("DoorHandle", 0.02f, 0.12f, at + new Vector3(0.38f, 1.0f, -0.05f), Mat(new Color32(190, 194, 198, 255), 0.85f, 0.9f), g);
    }

    // ================================================================== textures

    Texture2D TileTexture()
    {
        const int n = 128;
        var tex = NewTex("Gen_FloorTiles", n, n);
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool grout = x % 64 < 2 || y % 64 < 2;
                bool alt = ((x / 64) + (y / 64)) % 2 == 0;
                Color c = grout ? new Color32(160, 156, 148, 255) : (alt ? floorColorA : floorColorB);
                float speck = (Mathf.PerlinNoise(x * 0.4f, y * 0.4f) - 0.5f) * 0.05f;
                px[y * n + x] = (Color32)(c + new Color(speck, speck, speck, 0));
            }
        return Finish(tex, px);
    }

    Texture2D SkyTexture()
    {
        const int w = 64, h = 128;
        var tex = NewTex("Gen_Sky", w, h);
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float t = y / (float)h;
                Color c = Color.Lerp(new Color(0.93f, 0.96f, 1f), new Color(0.55f, 0.75f, 0.95f), t);
                float cloud = Mathf.Clamp01((Mathf.PerlinNoise(x * 0.06f, y * 0.12f) - 0.55f) * 3f) * (t > 0.4f ? 1f : 0.3f);
                px[y * w + x] = (Color32)Color.Lerp(c, Color.white, cloud * 0.7f);
            }
        return Finish(tex, px);
    }

    Texture2D WhiteboardTexture()
    {
        const int w = 512, h = 256;
        var tex = NewTex("Gen_Whiteboard", w, h);
        var px = new Color32[w * h];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(250, 251, 252, 255);
        Color32 black = new Color32(40, 40, 45, 255), blue = new Color32(40, 80, 200, 255), red = new Color32(210, 50, 50, 255), grey = new Color32(150, 150, 160, 255);
        // a simple ray diagram: a glass block, the normal, and a ray bending through it
        Line(px, w, h, 70, 150, 230, 150, black, 3);   // top of block
        Line(px, w, h, 70, 90, 230, 90, black, 3);     // bottom of block
        Line(px, w, h, 70, 90, 70, 150, black, 3);
        Line(px, w, h, 230, 90, 230, 150, black, 3);
        for (int y = 60; y < 220; y += 14) Line(px, w, h, 130, y, 130, y + 7, grey, 2);   // dashed normal
        Line(px, w, h, 80, 215, 130, 150, red, 3);     // incident ray
        Line(px, w, h, 130, 150, 160, 90, red, 3);     // refracted ray (bends towards the normal)
        Line(px, w, h, 160, 90, 210, 25, red, 3);      // emergent ray
        // a plane mirror diagram on the right
        Line(px, w, h, 300, 120, 470, 120, black, 4);
        for (int x = 305; x < 470; x += 12) Line(px, w, h, x, 120, x + 8, 128, grey, 2);   // hatching behind the mirror
        for (int y = 40; y < 120; y += 12) Line(px, w, h, 385, y, 385, y + 6, grey, 2);
        Line(px, w, h, 320, 45, 385, 120, blue, 3);
        Line(px, w, h, 385, 120, 450, 45, blue, 3);
        return Finish(tex, px);
    }

    Texture2D ChartTexture()
    {
        const int w = 512, h = 320;
        var tex = NewTex("Gen_Chart", w, h);
        var px = new Color32[w * h];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(246, 244, 236, 255);
        Color32[] groups =
        {
            new Color32(240, 120, 110, 255), new Color32(250, 180, 100, 255), new Color32(130, 190, 230, 255),
            new Color32(140, 210, 160, 255), new Color32(200, 170, 230, 255), new Color32(250, 220, 110, 255)
        };
        int cols = 18, rows = 7;
        float cw = (w - 40) / (float)cols, chh = (h - 60) / (float)rows;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                bool present = r == 0 ? (c == 0 || c == 17) : r < 3 ? (c < 2 || c > 11) : true;
                if (!present) continue;
                Color32 col = c < 2 ? groups[0] : c < 12 ? groups[2] : c < 16 ? groups[3] : c == 16 ? groups[5] : groups[4];
                if (r >= 3 && c >= 2 && c < 12) col = groups[1];
                int x0 = 20 + Mathf.RoundToInt(c * cw) + 2, y0 = h - 40 - Mathf.RoundToInt((r + 1) * chh) + 2;
                int x1 = x0 + Mathf.RoundToInt(cw) - 4, y1 = y0 + Mathf.RoundToInt(chh) - 4;
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) if (x >= 0 && y >= 0 && x < w && y < h) px[y * w + x] = col;
            }
        // title bar
        for (int y = h - 28; y < h - 12; y++) for (int x = 150; x < 362; x++) px[y * w + x] = new Color32(60, 80, 110, 255);
        return Finish(tex, px);
    }

    Texture2D WoodTexture()
    {
        const int w = 256, h = 64;
        var tex = NewTex("Gen_Wood", w, h);
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float grain = Mathf.PerlinNoise(x * 0.02f, y * 0.35f) * 0.6f + Mathf.PerlinNoise(x * 0.12f, y * 1.4f) * 0.4f;
                byte b = (byte)(Mathf.Clamp01(0.82f + Mathf.Sin(grain * 18f) * 0.08f) * 255f);
                px[y * w + x] = new Color32(b, b, b, 255);
            }
        return Finish(tex, px);
    }

    static void Line(Color32[] px, int w, int h, int x0, int y0, int x1, int y1, Color32 c, int thick)
    {
        int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
        for (int i = 0; i <= steps; i++)
        {
            float t = steps == 0 ? 0f : i / (float)steps;
            int cx = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), cy = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
            for (int dy = -thick / 2; dy <= thick / 2; dy++)
                for (int dx = -thick / 2; dx <= thick / 2; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (x >= 0 && y >= 0 && x < w && y < h) px[y * w + x] = c;
                }
        }
    }

    Texture2D NewTex(string name, int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat };
        _generated.Add(t);
        return t;
    }

    static Texture2D Finish(Texture2D t, Color32[] px)
    {
        t.SetPixels32(px);
        t.Apply(true);
        return t;
    }

    // ================================================================== helpers

    Transform Group(string name)
    {
        var g = new GameObject(name).transform;
        g.SetParent(_root, false);
        return g;
    }

    GameObject Box(string name, Vector3 size, Vector3 localPos, Material m, Transform parent = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent ? parent : _root, false);
        go.transform.localPosition = localPos;
        go.AddComponent<MeshFilter>().sharedMesh = Track(BoxMesh(size));
        Finalise(go, m);
        return go;
    }

    GameObject Cylinder(string name, float r, float h, Vector3 localPos, Material m, Transform parent = null, bool capTop = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent ? parent : _root, false);
        go.transform.localPosition = localPos;
        go.AddComponent<MeshFilter>().sharedMesh = Track(CylinderMesh(r, r, h, 20, capTop, -h * 0.5f));
        Finalise(go, m);
        return go;
    }

    /// <summary>A cone with its top cut off, standing on its base at localPos.</summary>
    GameObject Frustum(string name, float rBottom, float rTop, float h, Vector3 localPos, Material m, Transform parent = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent ? parent : _root, false);
        go.transform.localPosition = localPos;
        go.AddComponent<MeshFilter>().sharedMesh = Track(CylinderMesh(rBottom, rTop, h, 24, false, 0f));
        Finalise(go, m);
        return go;
    }

    GameObject Sphere(string name, float d, Vector3 localPos, Material m, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        var c = go.GetComponent<Collider>();
        if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
        go.transform.SetParent(parent ? parent : _root, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * d;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    static void Finalise(GameObject go, Material m)
    {
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = m;
        mr.shadowCastingMode = ShadowCastingMode.Off;   // the room never shades the practical bench
    }

    readonly Dictionary<string, Material> _matCache = new Dictionary<string, Material>();

    Material Mat(Color c, float smooth, float metal, bool transparent = false, Texture2D tex = null, Vector2 tiling = default, Color emission = default)
    {
        string key = $"{c}|{smooth}|{metal}|{transparent}|{(tex ? tex.name : "")}|{tiling}|{emission}";
        if (_matCache.TryGetValue(key, out var cached) && cached) return cached;

        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (!sh) sh = Shader.Find("Standard");
        var m = new Material(sh) { name = "Gen_Lab_" + ColorUtility.ToHtmlStringRGBA(c) };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (tex)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            Vector2 tl = tiling == default ? Vector2.one : tiling;
            if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", tl);
            m.mainTextureScale = tl;
        }
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission == default ? Color.black : emission);
        if (emission != default && tex && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex);

        if (transparent)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetShaderPassEnabled("DepthOnly", false);
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        _matCache[key] = m;
        _generated.Add(m);
        return m;
    }

    Mesh Track(Mesh m) { _generated.Add(m); return m; }

    static Mesh BoxMesh(Vector3 s)
    {
        Vector3 h = s * 0.5f;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        void Face(Vector3 c, Vector3 u, Vector3 w, float su, float sw)
        {
            int b = v.Count;
            v.Add(c - u - w); v.Add(c - u + w); v.Add(c + u + w); v.Add(c + u - w);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
            t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
        }
        Face(new Vector3(0, h.y, 0), new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z), s.x, s.z);
        Face(new Vector3(0, -h.y, 0), new Vector3(0, 0, h.z), new Vector3(h.x, 0, 0), s.z, s.x);
        Face(new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z), new Vector3(0, h.y, 0), s.z, s.y);
        Face(new Vector3(-h.x, 0, 0), new Vector3(0, h.y, 0), new Vector3(0, 0, h.z), s.y, s.z);
        Face(new Vector3(0, 0, h.z), new Vector3(0, h.y, 0), new Vector3(h.x, 0, 0), s.y, s.x);
        Face(new Vector3(0, 0, -h.z), new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0), s.x, s.y);
        var m = new Mesh { name = "Gen_LabBox" };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    /// <summary>Cylinder or cut cone. baseY = height of the bottom ring in local space.</summary>
    static Mesh CylinderMesh(float rBottom, float rTop, float h, int seg, bool capTop, float baseY)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
            v.Add(new Vector3(cx * rTop, baseY + h, cz * rTop));
            v.Add(new Vector3(cx * rBottom, baseY, cz * rBottom));
        }
        int top = v.Count; v.Add(new Vector3(0, baseY + h, 0));
        int bot = v.Count; v.Add(new Vector3(0, baseY, 0));
        for (int i = 0; i < seg; i++)
        {
            int a0 = i * 2, b0 = a0 + 1, a1 = ((i + 1) % seg) * 2, b1 = a1 + 1;
            t.Add(a0); t.Add(a1); t.Add(b0);
            t.Add(a1); t.Add(b1); t.Add(b0);
            if (capTop) { t.Add(top); t.Add(a1); t.Add(a0); }
            t.Add(bot); t.Add(b0); t.Add(b1);
        }
        // make every face point outwards
        Vector3 inside = new Vector3(0, baseY + h * 0.5f, 0);
        for (int k = 0; k < t.Count; k += 3)
        {
            Vector3 p0 = v[t[k]], p1 = v[t[k + 1]], p2 = v[t[k + 2]];
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), (p0 + p1 + p2) / 3f - inside) < 0f) { int tmp = t[k + 1]; t[k + 1] = t[k + 2]; t[k + 2] = tmp; }
        }
        var m = new Mesh { name = "Gen_LabCylinder" };
        m.SetVertices(v); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    // ================================================================== save as prefab

#if UNITY_EDITOR
    [ContextMenu("Save as prefab")]
    public void SaveAsPrefab()
    {
        if (transform.childCount == 0) Build();
        const string folder = "Assets/Generated";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Generated");
        string dataPath = folder + "/LabRoom_Data.asset";
        string prefabPath = folder + "/LabRoom.prefab";
        var container = ScriptableObject.CreateInstance<ScriptableObject>();
        AssetDatabase.CreateAsset(container, dataPath);
        var saved = new HashSet<Object>();
        void Save(Object o)
        {
            if (!o || saved.Contains(o) || EditorUtility.IsPersistent(o)) return;
            saved.Add(o);
            AssetDatabase.AddObjectToAsset(o, container);
        }
        foreach (var mf in GetComponentsInChildren<MeshFilter>(true)) Save(mf.sharedMesh);
        foreach (var r in GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
            {
                if (!m || EditorUtility.IsPersistent(m)) continue;
                foreach (var prop in new[] { "_BaseMap", "_MainTex", "_EmissionMap" })
                    if (m.HasProperty(prop) && m.GetTexture(prop)) Save(m.GetTexture(prop));
                Save(m);
            }
        AssetDatabase.SaveAssets();
        PrefabUtility.SaveAsPrefabAssetAndConnect(gameObject, prefabPath, InteractionMode.UserAction);
        AssetDatabase.Refresh();
        Debug.Log("[LabRoom] Saved prefab to " + prefabPath);
    }
#endif
}
