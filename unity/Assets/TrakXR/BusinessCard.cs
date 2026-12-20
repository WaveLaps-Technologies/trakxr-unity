// Copyright 2026 Wavelaps. All rights reserved.
// Proprietary and confidential: use only with a valid TrakXR licence key. See LICENSE.
using System;
using System.Linq;
using UnityEngine;

// An AR business card flat on the poster: it scales in on the first find, three buttons pop out, then it floats.
// The page draws the card and button pictures on a canvas and hands them over as PNG data.
public partial class TrakXRBridge
{
  [Serializable] class CardInfo { public float cw, ch, cardY, d, rowY, step; public bool rotated; public string face, shadow; public float shadowW, shadowH; public string[] ids, buttons; }
  class Button { public string id; public Transform t; public Renderer r; public Vector3 home; public float delay, press; }

  CardInfo info;
  Transform card;
  Renderer face, shade;
  Button[] buttons;
  float introT = -1, idleT;
  bool introDone;

  static Texture2D Picture(string dataUrl)
  {
    var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
    t.LoadImage(Convert.FromBase64String(dataUrl.Substring(dataUrl.IndexOf(',') + 1)));
    return t;
  }

  public void Card(string json)
  {
    info = JsonUtility.FromJson<CardInfo>(json);
    var root = Node("Card layout", Poster());
    if (info.rotated) root.localRotation = Quaternion.Euler(0, 0, -90);
    card = Node("Card", root);
    card.localPosition = new Vector3(0, info.cardY, 0);
    var clear = new Color(1, 1, 1, 0);
    // Towards the viewer is -z.
    shade = Quad("Shadow", card, Unlit(Picture(info.shadow), clear, 1));
    shade.transform.localPosition = new Vector3(0, -info.ch * 0.03f, -0.001f);
    shade.transform.localScale = new Vector3(info.shadowW, info.shadowH, 1);
    face = Quad("Face", card, Unlit(Picture(info.face), clear, 2));
    face.transform.localScale = new Vector3(info.cw, info.ch, 1);
    buttons = info.buttons.Select((png, i) =>
    {
      var r = Quad(info.ids[i], root, Unlit(Picture(png), clear, 3));
      r.gameObject.AddComponent<BoxCollider>().size = new Vector3(1, 1, 0.01f);
      r.gameObject.SetActive(false);
      return new Button { id = info.ids[i], t = r.transform, r = r, home = new Vector3((i - 1) * info.step, info.rowY, -0.02f), delay = 0.45f + i * 0.12f };
    }).ToArray();
  }

  // x y from the bottom left of the view, 0..1.
  public void Tap(string csv)
  {
    if (buttons == null) return;
    var v = Numbers(csv);
    Physics.SyncTransforms();
    if (!Physics.Raycast(cam.ViewportPointToRay(new Vector3(v[0], v[1], 0)), out var hit)) return;
    var b = buttons.FirstOrDefault(x => x.t == hit.transform);
    if (b == null || b.r.sharedMaterial.color.a <= 0.5f) return;
    b.press = 1;
    TrakXRAction(b.id);
  }

  static float EaseOutBack(float t) => 1 + 2.9f * Mathf.Pow(t - 1, 3) + 1.9f * Mathf.Pow(t - 1, 2);
  static float Smooth(float t) => t * t * (3 - 2 * t);

  void TickCard()
  {
    if (card == null || !anchor.gameObject.activeSelf) return;
    var dt = Mathf.Min(Time.deltaTime, 0.1f);
    if (!introDone) { introDone = true; introT = 0; }
    if (introT >= 0) introT += dt;
    var t = introT >= 0 ? introT : 99;
    var k = Mathf.Min(t / 0.45f, 1);
    card.localScale = Vector3.one * (0.6f + 0.4f * EaseOutBack(k));
    Alpha(face, Smooth(k));
    Alpha(shade, Smooth(k) * 0.9f);
    idleT += dt;
    var f = Mathf.Clamp01((t - 0.5f) / 0.6f);
    face.transform.localPosition = new Vector3(0, 0, -(0.012f * f + 0.006f * f * Mathf.Sin(idleT * 1.6f)));
    var from = new Vector3(0, info.cardY + info.ch * 0.2f, -0.005f);
    foreach (var b in buttons)
    {
      var p = Mathf.Clamp01((t - b.delay) / 0.5f);
      b.t.gameObject.SetActive(p > 0);
      if (p <= 0) continue;
      var m = Smooth(p);
      var at = Vector3.Lerp(from, b.home, m);
      at.z = b.home.z * m - 0.008f * f * Mathf.Sin(idleT * 2 + b.delay * 9);
      b.t.localPosition = at;
      b.press = Mathf.Max(0, b.press - dt / 0.25f);
      b.t.localScale = Vector3.one * (info.d * Mathf.Max(EaseOutBack(p), 0.001f) * (1 - 0.15f * Mathf.Sin(b.press * Mathf.PI)));
      Alpha(b.r, Mathf.Min(p * 2, 1));
    }
    if (introT > 3) introT = -1;
  }
}
