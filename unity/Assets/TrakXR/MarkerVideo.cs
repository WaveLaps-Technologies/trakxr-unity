// Copyright 2026 Wavelaps. All rights reserved.
// Proprietary and confidential: use only with a valid TrakXR licence key. See LICENSE.
using UnityEngine;
using UnityEngine.Video;

// A video on the poster: upright, keeping its own shape, fitted inside the poster. Hidden and paused while lost.
public partial class TrakXRBridge
{
  VideoPlayer video;
  Renderer screen;
  float posterW, posterH, fade, reported;
  bool turned, shown;

  [System.Serializable] class VideoInfo { public string url; public float w, h; public bool rotated; }

  public void Video(string json)
  {
    var info = JsonUtility.FromJson<VideoInfo>(json);
    turned = info.rotated; posterW = turned ? info.h : info.w; posterH = turned ? info.w : info.h;
    video = gameObject.AddComponent<VideoPlayer>();
    video.playOnAwake = false;
    video.source = VideoSource.Url;
    video.url = info.url;
    video.isLooping = true;
    video.renderMode = VideoRenderMode.APIOnly;
    video.audioOutputMode = VideoAudioOutputMode.Direct;
    video.SetDirectAudioMute(0, true);
    screen = Quad("Screen", Poster(), Unlit(Texture2D.blackTexture, new Color(1, 1, 1, 0), 1));
    if (turned) screen.transform.localRotation = Quaternion.Euler(0, 0, -90);
    video.Prepare();
  }

  public void Sound(string _) { if (video != null) video.SetDirectAudioMute(0, false); }

  void TickVideo()
  {
    if (video == null) return;
    var tracked = anchor != null && anchor.gameObject.activeSelf;
    if (tracked != shown) { shown = tracked; if (tracked) video.Play(); else video.Pause(); }
    var ready = video.isPrepared && video.texture != null;
    if (ready)
    {
      screen.sharedMaterial.mainTexture = video.texture;
      float va = (float)video.texture.width / video.texture.height, s = Mathf.Min(posterW / va, posterH);
      screen.transform.localScale = new Vector3(s * va, s, 1);
      if (tracked) fade = Mathf.Min(1, fade + Time.deltaTime / 0.3f);
    }
    Alpha(screen, fade * fade * (3 - 2 * fade));
    if ((reported += Time.deltaTime) > 0.5f)
    {
      reported = 0;
      TrakXRReport("{\"video\":{\"ready\":" + (ready ? "true" : "false") + ",\"playing\":" + (video.isPlaying ? "true" : "false") +
        ",\"frame\":" + video.frame + "}}");
    }
  }
}
