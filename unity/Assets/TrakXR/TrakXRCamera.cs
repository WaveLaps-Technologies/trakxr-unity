// Copyright 2026 Wavelaps. All rights reserved.
// Proprietary and confidential: use only with a valid TrakXR licence key. See LICENSE.
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;

// The bridge to the page. TrakXR tracks in JavaScript (web/trakxr-unity.js) and draws the camera picture; Unity draws
// on a transparent canvas above it. The page calls these methods with SendMessage on the "TrakXR" object.
// Coordinates from TrakXR are right handed (x right, y up, camera looks down -z); Unity looks down +z, so z flips.
public partial class TrakXRBridge : MonoBehaviour
{
#if UNITY_WEBGL && !UNITY_EDITOR
  [DllImport("__Internal")] static extern void TrakXRReport(string json);
  [DllImport("__Internal")] static extern void TrakXRAction(string id);
#else
  static void TrakXRReport(string json) { Debug.Log(json); }
  static void TrakXRAction(string id) { Debug.Log(id); }
#endif
  Camera cam;

  void Awake()
  {
    cam = Camera.main;
    cam.clearFlags = CameraClearFlags.SolidColor;
    cam.allowHDR = cam.allowMSAA = false; // an in-between buffer would lose the see-through parts
    cam.backgroundColor = new Color(0, 0, 0, 0);
  }

  static float[] Numbers(string csv) => csv.Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();

  // 16 projection (column major), rotation x y z w, position x y z.
  public void Cam(string csv)
  {
    var v = Numbers(csv);
    var p = new Matrix4x4();
    for (int i = 0; i < 16; i++) p[i] = v[i];
    cam.projectionMatrix = p;
    cam.transform.SetPositionAndRotation(new Vector3(v[20], v[21], -v[22]), new Quaternion(-v[16], -v[17], v[18], v[19]));
  }

  static Material Unlit(Texture texture, Color color, int order)
  {
    var m = new Material(Resources.Load<Shader>("Unlit")) { mainTexture = texture, color = color };
    m.renderQueue = 3000 + order;
    return m;
  }

  // A flat picture facing -z (towards a camera that looks down +z).
  static Renderer Quad(string name, Transform parent, Material material)
  {
    var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
    Destroy(go.GetComponent<Collider>());
    go.name = name;
    go.transform.SetParent(parent, false);
    var r = go.GetComponent<Renderer>();
    r.sharedMaterial = material;
    return r;
  }

  static Transform Node(string name, Transform parent)
  {
    var t = new GameObject(name).transform;
    t.SetParent(parent, false);
    return t;
  }

  static void Alpha(Renderer r, float a) { var c = r.sharedMaterial.color; c.a = a; r.sharedMaterial.color = c; }

  void Update() { TickVideo(); TickCard(); TickWorld(); }
}
