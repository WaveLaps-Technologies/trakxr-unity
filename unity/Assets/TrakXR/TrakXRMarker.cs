// Copyright 2026 Wavelaps. All rights reserved.
// Proprietary and confidential: use only with a valid TrakXR licence key. See LICENSE.
using UnityEngine;

// The tracked poster. The tracker's pose is the poster in the camera's frame (camera at the origin, x right, y up,
// z forward), one poster height per unit: the same axes as Unity, so it goes onto a Transform as it is.
public partial class TrakXRBridge
{
  Transform anchor;

  Transform Poster()
  {
    if (anchor == null) { anchor = Node("Poster", null); anchor.gameObject.SetActive(false); }
    return anchor;
  }

  // 16 numbers, row major.
  public void Found(string csv)
  {
    var v = Numbers(csv);
    var right = new Vector3(v[0], v[4], v[8]);
    var up = new Vector3(v[1], v[5], v[9]);
    var forward = new Vector3(v[2], v[6], v[10]);
    var a = Poster();
    a.SetPositionAndRotation(new Vector3(v[3], v[7], v[11]), Quaternion.LookRotation(forward, up));
    a.localScale = Vector3.one * right.magnitude;
    a.gameObject.SetActive(true);
  }

  public void Lost(string _) { Poster().gameObject.SetActive(false); }
}
