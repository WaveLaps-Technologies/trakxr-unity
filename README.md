# TrakXR samples for Unity WebGL

Starter web AR pages combining the [TrakXR SDK](https://www.npmjs.com/package/@wavelaps/trakxr-sdk) (`^0.1.6`) with [Unity](https://unity.com) **WebGL** (Unity running directly inside the browser): play a video on a printed poster, show an interactive AR business card on the poster, or tap the floor to place a 3D scene.

The prebuilt Unity player is already in `Build/`, so you do **not** need Unity installed just to run the samples.

- **Docs & glossary:** [trakxrdocs.wavelaps.com](https://trakxrdocs.wavelaps.com)
- **Get an API key & build targets:** [console.trakxr.wavelaps.com](https://console.trakxr.wavelaps.com)
- **Public SDK build files:** [github.com/WaveLaps-Technologies/trakxr-sdk](https://github.com/WaveLaps-Technologies/trakxr-sdk)

## Run locally

```sh
npm install
npm start          # http://localhost:8791/landing.html
```

1. Replace `'YOUR_API_KEY'` in each HTML page with your key from [console.trakxr.wavelaps.com](https://console.trakxr.wavelaps.com).
2. Phones require **HTTPS** for camera access — open the pages through an HTTPS URL serving this folder.
3. For the poster pages, open `image-targets/skylark_horizontal.jpg` on a screen (or print it) and point your phone camera at it.

## Pages

| Page | What it does |
|---|---|
| `marker-video.html` | Plays a video locked onto the printed poster (**marker tracking**) |
| `marker-business-card.html` | Shows an interactive business card with buttons on the poster |
| `world-place.html` | Tap the floor to place a 3D scene, pinch to resize, twist to rotate (**world tracking**) |

## How it fits together

The web page runs the camera and tracking. Unity only renders your 3D scene onto a **see-through canvas** (a transparent drawing layer laid over the live camera video). `trakxr-unity.js` forwards the camera frame and **poses** (3D positions + rotations) to the `TrakXR` object inside Unity, and `unity/Assets/TrakXR` automatically converts them into Unity's **left-handed axes**.

## Rebuild the Unity player

Open `unity/` in Unity `6000.6.12f1` (free Personal licence works) with **WebGL Build Support** installed, run **TrakXR > Build WebGL**, and copy `unity-build/Build/` over `Build/`.

## Key terms

| Term | Plain-English meaning |
| --- | --- |
| **Unity WebGL** | Exporting a Unity project so it runs in a web browser with no app download or plugin. |
| **See-through canvas** | A transparent 3D layer drawn directly on top of the live camera feed. |
| **Pose** | An object's position and rotation in 3D space, sent from TrakXR to Unity on each frame. |
| **Left-handed axes** | Unity's 3D coordinate convention (+X right, +Y up, +Z forward). TrakXR converts poses automatically so models face the right way. |
| **Marker tracking / image target** | Recognizing a flat printed poster or card and pinning 3D content or video onto it. |
| **World tracking** | Detecting the floor around your phone so users can place 3D objects with no printed poster. |

More terms: [trakxrdocs.wavelaps.com/glossary.html](https://trakxrdocs.wavelaps.com/glossary.html).

See `LICENSE` and `THIRD_PARTY_NOTICES.md`.
