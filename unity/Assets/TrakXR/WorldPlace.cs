// Copyright 2026 Wavelaps. All rights reserved.
// Proprietary and confidential: use only with a valid TrakXR licence key. See LICENSE.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// The forest scene on the floor. The page decides where (ring, tap, pinch, twist); this draws it. Layout numbers are in
// Kenney kit units (1 = one Nature Kit tile), written for a right-handed scene: z and turns about y are negated here.
public partial class TrakXRBridge
{
  const float KitScale = 0.28f, PatchR = 1.45f, PatchTop = 0.08f, FoxLength = 0.85f, FoxPathR = 0.5f, FoxSpeed = 0.45f;
  static readonly (string name, float x, float z, float yaw, float scale, float shadow)[] Pieces = {
    ("tree_pineRoundC", -0.8f, -0.5f, 0.3f, 1.0f, 0.32f), ("tree_oak", 0.7f, -0.75f, 1.2f, 1.1f, 0.38f),
    ("tree_default", -0.15f, -1.1f, 2.0f, 0.9f, 0.34f), ("stump_round", 1.0f, 0.3f, 0f, 1.0f, 0.2f),
    ("rock_largeA", -1.0f, 0.5f, 0.8f, 0.9f, 0.36f), ("rock_smallC", 0.45f, 0.95f, 0.4f, 1.0f, 0.18f),
    ("grass_large", -0.45f, 1.0f, 0f, 1.0f, 0f), ("grass_large", 1.15f, -0.2f, 1.5f, 0.8f, 0f),
    ("mushroom_red", 0f, 0f, 0f, 1.2f, 0f) };

  Transform ring, scene, pop, fox, foxShadow;
  float ringSize, foxAngle, popT = -1;
  PlayableGraph walk;
  Texture2D blob;

  static float Deg(float rad) => rad * Mathf.Rad2Deg;

  // The page sends one line a frame: ring on, ring x y z, ring scale, placed, x y z, turn, scale.
  public void World(string csv)
  {
    var v = Numbers(csv);
    if (scene == null) BuildWorld();
    ring.gameObject.SetActive(v[0] > 0);
    ring.localPosition = new Vector3(v[1], v[2], -v[3]);
    ringSize = v[4];
    if (v[5] > 0 && !scene.gameObject.activeSelf) popT = 0;
    scene.gameObject.SetActive(v[5] > 0);
    scene.localPosition = new Vector3(v[6], v[7], -v[8]);
    scene.localRotation = Quaternion.Euler(0, -Deg(v[9]), 0);
    scene.localScale = Vector3.one * v[10];
  }

  static Renderer Shape(string name, Transform parent, Vector3[] points, int[] triangles, Material material)
  {
    var mesh = new Mesh { vertices = points, triangles = triangles };
    mesh.RecalculateNormals();
    var t = Node(name, parent);
    t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
    var r = t.gameObject.AddComponent<MeshRenderer>();
    r.sharedMaterial = material;
    return r;
  }

  Transform Blob(Transform parent, float radius, float opacity, float x, float y, float z)
  {
    var r = Quad("Shadow", parent, Unlit(blob, new Color(1, 1, 1, opacity), 1));
    r.transform.localPosition = new Vector3(x, y, z);
    r.transform.localRotation = Quaternion.Euler(90, 0, 0);
    r.transform.localScale = new Vector3(radius * 2, radius * 2, 1);
    return r.transform;
  }

  // Flat shaded: every triangle gets its own three corners.
  void Faces(Transform parent, List<Vector3> corners, Color color)
  {
    var order = new int[corners.Count];
    for (int i = 0; i < order.Length; i++) order[i] = i;
    var m = new Material(Resources.Load<Shader>("Flat")) { color = color };
    Shape("Patch", parent, corners.ToArray(), order, m).transform.localPosition = new Vector3(0, PatchTop / 2, 0);
  }

  void GroundPatch(Transform parent)
  {
    const int n = 14; float h = PatchTop / 2;
    Vector3 At(int i, float r, float y) { var a = i / (float)n * Mathf.PI * 2; return new Vector3(r * Mathf.Sin(a), y, r * Mathf.Cos(a)); }
    var sides = new List<Vector3>(); var top = new List<Vector3>();
    for (int i = 0; i < n; i++)
    {
      Vector3 a = At(i, PatchR, h), b = At(i, PatchR * 0.94f, -h), c = At(i + 1, PatchR * 0.94f, -h), d = At(i + 1, PatchR, h);
      sides.AddRange(new[] { a, d, b, b, d, c });
      top.AddRange(new[] { new Vector3(0, h, 0), a, d });
    }
    Color Hex(string s) { ColorUtility.TryParseHtmlString(s, out var c); return c; }
    Faces(parent, sides, Hex("#8a6440"));
    Faces(parent, top, Hex("#79b84a"));
  }

  // A glTF model turned half round, so the layout's right-handed numbers land where they should.
  GameObject Model(string name, Transform parent)
  {
    var go = Instantiate(Resources.Load<GameObject>("Models/" + name), parent, false);
    go.transform.localRotation = Quaternion.Euler(0, 180, 0) * go.transform.localRotation;
    foreach (var r in go.GetComponentsInChildren<Renderer>())
      foreach (var m in r.materials)
      {
        // The Kenney kit is marked fully metallic, which the other samples show as a deep, muted tone. Tone it to match.
        if (name != "fox") m.SetColor("baseColorFactor", m.GetColor("baseColorFactor") * new Color(0.42f, 0.42f, 0.42f, 1));
        m.SetFloat("metallicFactor", 0); m.SetFloat("roughnessFactor", 1);
      }
    return go;
  }

  void BuildWorld()
  {
    blob = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
    for (int y = 0; y < 64; y++)
      for (int x = 0; x < 64; x++)
      {
        float r = new Vector2(x - 31.5f, y - 31.5f).magnitude / 32;
        float a = r < 0.55f ? Mathf.Lerp(1, 0.55f, r / 0.55f) : Mathf.Lerp(0.55f, 0, (r - 0.55f) / 0.45f);
        blob.SetPixel(x, y, new Color(0, 0, 0, a));
      }
    blob.Apply();

    // One light only: a second one draws every model again on top, and that pass flickers against the first on phones.
    // So reuse the default scene light (colour and strength are the old two added up). No real-time shadows: they crawl.
    var sun = FindAnyObjectByType<Light>();
    sun.color = new Color(1f, 0.97f, 0.89f);
    sun.intensity = 1.5f;
    sun.shadows = LightShadows.None;
    sun.transform.rotation = Quaternion.LookRotation(new Vector3(-1.5f, -3, 2));
    RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
    RenderSettings.ambientLight = new Color(0.62f, 0.64f, 0.6f);

    scene = Node("Scene", null);
    pop = Node("Pop", scene);
    var diorama = Node("Diorama", pop);
    diorama.localScale = Vector3.one * KitScale;
    GroundPatch(diorama);
    Blob(diorama, PatchR * 1.35f, 0.5f, 0, 0.002f, 0);
    foreach (var p in Pieces)
    {
      var spot = Node(p.name, diorama);
      spot.localPosition = new Vector3(p.x, PatchTop, -p.z);
      spot.localRotation = Quaternion.Euler(0, -Deg(p.yaw), 0);
      spot.localScale = Vector3.one * p.scale;
      Model(p.name, spot);
      if (p.shadow > 0) Blob(diorama, p.shadow * p.scale, 0.45f, p.x, PatchTop + 0.003f, -p.z);
    }

    fox = Node("Fox", diorama);
    var body = Model("fox", fox);
    var bounds = new Bounds();
    var first = true;
    foreach (var r in body.GetComponentsInChildren<Renderer>())
    {
      var box = r.bounds;
      // A skinned renderer's world bounds are not settled on the first frame; its mesh's are.
      if (r is SkinnedMeshRenderer s) { s.updateWhenOffscreen = true; box = s.sharedMesh.bounds; }
      if (first) { bounds = box; first = false; } else bounds.Encapsulate(box);
    }
    fox.localScale = Vector3.one * (FoxLength / Mathf.Max(bounds.size.x, bounds.size.z)); // measured before the patch is scaled
    fox.localPosition = new Vector3(0, PatchTop, 0);
    Walk(body);
    foxShadow = Blob(diorama, 0.32f, 0.5f, 0, PatchTop + 0.004f, 0);

    ring = Node("Ring", null);
    const int seg = 48;
    var pts = new Vector3[(seg + 1) * 2]; var tri = new List<int>();
    var disc = new Vector3[seg + 2]; var fan = new List<int>();
    for (int k = 0; k <= seg; k++)
    {
      var a = k / (float)seg * Mathf.PI * 2; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
      pts[2 * k] = dir * 0.17f; pts[2 * k + 1] = dir * 0.21f; disc[k + 1] = dir * 0.17f;
      if (k < seg) { tri.AddRange(new[] { 2 * k, 2 * k + 1, 2 * k + 3, 2 * k, 2 * k + 3, 2 * k + 2 }); fan.AddRange(new[] { 0, k + 1, k + 2 }); }
    }
    Shape("Edge", ring, pts, tri.ToArray(), Unlit(Texture2D.whiteTexture, new Color(1, 1, 1, 0.95f), 2));
    Shape("Disc", ring, disc, fan.ToArray(), Unlit(Texture2D.whiteTexture, new Color(1, 1, 1, 0.18f), 2));
  }

  // Plays the model's "Walk" clip in a loop, whichever way the importer set the model up.
  void Walk(GameObject body)
  {
    var legacy = body.GetComponentInChildren<Animation>();
    if (legacy != null) { legacy["Walk"].wrapMode = WrapMode.Loop; legacy.Play("Walk"); return; }
    var clip = System.Array.Find(Resources.LoadAll<AnimationClip>("Models/fox"), c => c.name == "Walk");
    if (clip == null) { Debug.LogError("fox: no Walk clip"); return; }
    var animator = body.GetComponentInChildren<Animator>() ?? body.AddComponent<Animator>();
    walkClip = AnimationPlayableUtilities.PlayClip(animator, clip, out walk);
    walkLength = clip.length;
  }

  AnimationClipPlayable walkClip;
  float walkLength;

  void TickWorld()
  {
    if (scene == null) return;
    var dt = Mathf.Min(Time.deltaTime, 0.1f);
    if (walk.IsValid() && walkClip.GetTime() >= walkLength) walkClip.SetTime(walkClip.GetTime() % walkLength);
    if (scene.gameObject.activeSelf)
    {
      foxAngle += dt * FoxSpeed;
      var at = new Vector3(Mathf.Cos(foxAngle) * FoxPathR, PatchTop, Mathf.Sin(foxAngle) * FoxPathR);
      fox.localPosition = at;
      fox.localRotation = Quaternion.Euler(0, -Deg(foxAngle + Mathf.PI), 0);
      foxShadow.localPosition = new Vector3(at.x, PatchTop + 0.004f, at.z);
      foxShadow.localRotation = Quaternion.Euler(90, -Deg(foxAngle + Mathf.PI), 0);
      foxShadow.localScale = new Vector3(0.45f, 0.9f, 1);
    }
    if (popT >= 0)
    {
      var t = Mathf.Min(1, (popT += dt) / 0.35f);
      pop.localScale = Vector3.one * Mathf.Max(0.001f, 1 + 2.2f * Mathf.Pow(t - 1, 3) + 1.2f * Mathf.Pow(t - 1, 2));
      if (t >= 1) popT = -1;
    }
    if (ring.gameObject.activeSelf) ring.localScale = Vector3.one * (ringSize * (1 + 0.06f * Mathf.Sin(Time.time * 4)));
  }
}
