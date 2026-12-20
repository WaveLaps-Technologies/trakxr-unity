// Copyright 2026 Wavelaps. All rights reserved.
// Proprietary and confidential: use only with a valid TrakXR licence key. See LICENSE.
using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Builds the WebGL player into ../unity-build: Unity menu TrakXR > Build WebGL, or -executeMethod TrakXRBuild.WebGL.
public static class TrakXRBuild
{
  [MenuItem("TrakXR/Build WebGL")]
  public static void WebGL()
  {
    var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
    new GameObject("TrakXR").AddComponent<TrakXRBridge>();
    EditorSceneManager.SaveScene(scene, "Assets/TrakXR/TrakXR.unity");

    PlayerSettings.companyName = "Wavelaps";
    PlayerSettings.productName = "TrakXR";
    PlayerSettings.colorSpace = ColorSpace.Gamma;
    PlayerSettings.runInBackground = true;
    PlayerSettings.preserveFramebufferAlpha = true; // the camera picture is the page behind the canvas
    PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
    PlayerSettings.WebGL.decompressionFallback = true; // any static server will do
    PlayerSettings.WebGL.nameFilesAsHashes = false;

    var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
    {
      scenes = new[] { "Assets/TrakXR/TrakXR.unity" }, target = BuildTarget.WebGL, locationPathName = "../unity-build",
    });
    if (report.summary.result != BuildResult.Succeeded) throw new Exception("WebGL build failed: " + report.summary.result);
  }
}
