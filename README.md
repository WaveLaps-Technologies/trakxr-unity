# TrakXR samples for Unity WebGL

The [TrakXR SDK](https://www.npmjs.com/package/@wavelaps/trakxr-sdk) with [Unity](https://unity.com) WebGL, for web AR
on phones: a video on a poster, an AR business card on a poster, and placing a forest scene on your floor.

The built player is in `Build/`, so you do not need Unity to run the samples.

## Run

```sh
npm install
npm start          # http://localhost:8791/landing.html
```

1. Write your key into each page's `apiKey: 'YOUR_API_KEY'` line.
2. Phones need https for the camera: open the pages through an https address that serves this folder.
3. For the poster pages, open `image-targets/skylark_horizontal.jpg` on a computer screen and point the phone at it.

## Pages

| Page | What it shows |
|---|---|
| `marker-video.html` | A video playing on the poster |
| `marker-business-card.html` | A business card with buttons on the poster |
| `world-place.html` | Tap the floor to place a scene, pinch to resize, twist to turn |

## How it fits together

The page keeps the camera and the tracking. Unity only draws, on a see-through canvas over the camera picture.
`trakxr-unity.js` sends the camera and poses to the `TrakXR` object in the scene; `unity/Assets/TrakXR` receives them
and converts them to Unity's left-handed axes.

## Rebuild the player

Open `unity/` with Unity 6000.6.12f1 (the free Personal licence is enough) with WebGL Build Support, run
**TrakXR > Build WebGL**, then copy `unity-build/Build/` over `Build/`.

See LICENSE and THIRD_PARTY_NOTICES.md.
