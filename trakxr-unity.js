// Copyright 2026 Wavelaps. All rights reserved.
// Proprietary and confidential: use only with a valid TrakXR licence key. See LICENSE.
// Puts a Unity WebGL build on top of the TrakXR camera. TrakXR draws the camera picture on its own canvas; Unity draws
// on a transparent canvas above it and is told what to show with SendMessage (unity/Assets/TrakXR/*.cs).
//   const view = TrakXRUnity.createView(); await view.ready
//   pipelineModule(view, {followPose}) - followPose true for world tracking, false for poster tracking.
window.TrakXRUnity = (() => {
  // Unity ends each frame by painting the whole canvas solid (alpha only), even with preserveFramebufferAlpha on, which
  // would hide the camera. Skip that one clear.
  const keepSeeThrough = canvas => {
    const getContext = canvas.getContext.bind(canvas)
    canvas.getContext = (type, attributes) => {
      // Unity turns smoothing off from its quality settings; ask for it, or thin edges shimmer as the phone moves.
      const gl = getContext(type, {...attributes, antialias: true})
      if (!gl || !gl.colorMask || gl.seeThrough) return gl
      const colorMask = gl.colorMask.bind(gl), clear = gl.clear.bind(gl)
      let alphaOnly = false
      gl.colorMask = (r, g, b, a) => { alphaOnly = !r && !g && !b && !!a; colorMask(r, g, b, a) }
      gl.clear = bits => clear(alphaOnly ? bits & ~gl.COLOR_BUFFER_BIT : bits)
      gl.seeThrough = true
      return gl
    }
  }

  // Unity runs its own frame loop, which drew before the tracker had that frame's pose, so objects trailed the camera
  // by a frame. Hold Unity's frame and run it right after the camera picture is drawn (onRender below). With no camera
  // frames for 100 ms it runs on its own again.
  let unityFrame = null, cameraAt = -1e9, turn = 0
  const nextFrame = window.requestAnimationFrame.bind(window)
  const runUnity = () => { const f = unityFrame; unityFrame = null; if (f) f(performance.now()) }
  window.requestAnimationFrame = f => {
    if (f.name !== 'MainLoop_runner') return nextFrame(f) // the name Unity's WebGL build gives its loop
    unityFrame = f
    const mine = ++turn // Unity passes the same function every frame, so count: one waiting chain at a time
    const wait = () => {
      if (mine !== turn || !unityFrame) return
      if (performance.now() - cameraAt > 100) runUnity()
      else nextFrame(wait)
    }
    return nextFrame(wait)
  }

  const createView = () => {
    const canvas = document.createElement('canvas')
    canvas.id = 'unity'
    canvas.tabIndex = -1
    canvas.style.cssText = 'position:fixed;inset:0;width:100%;height:100%;z-index:1;pointer-events:none;background:transparent'
    document.body.appendChild(canvas)
    keepSeeThrough(canvas)
    let unity = null
    const view = {
      state: {}, onAction: null,
      projection: null, position: [0, 0, 0], rotation: [0, 0, 0, 1],
      send: (method, value = '') => { if (unity) unity.SendMessage('TrakXR', method, String(value)) },
    }
    // What the C# side tells the page.
    window.TrakXRUnity.report = s => Object.assign(view.state, s)
    window.TrakXRUnity.action = id => view.onAction && view.onAction(id)
    view.ready = createUnityInstance(canvas, {
      dataUrl: 'Build/unity-build.data.unityweb',
      frameworkUrl: 'Build/unity-build.framework.js.unityweb',
      codeUrl: 'Build/unity-build.wasm.unityweb',
      streamingAssetsUrl: 'StreamingAssets',
      companyName: 'Wavelaps', productName: 'TrakXR', productVersion: '1.0',
      devicePixelRatio: Math.min(window.devicePixelRatio || 1, 2),
      webglContextAttributes: {alpha: true, premultipliedAlpha: true},
    }).then(u => { unity = u })
    return view
  }

  const pipelineModule = (view, {followPose = true} = {}) => ({
    name: 'trakxr-unity',
    onRender: () => { cameraAt = performance.now(); runUnity() },
    onUpdate: ({processCpuResult}) => {
      const r = processCpuResult && processCpuResult.reality
      if (!r) return
      if (r.intrinsics) {
        view.projection = Array.from(r.intrinsics) // column-major 4x4
        // The tracker asks for 0.01 to 1000, which wastes depth precision and can make touching surfaces flicker.
        const near = 0.1, far = 100
        view.projection[10] = -(far + near) / (far - near)
        view.projection[14] = -2 * far * near / (far - near)
      }
      if (followPose && r.rotation) view.rotation = [r.rotation.x, r.rotation.y, r.rotation.z, r.rotation.w]
      if (followPose && r.position) view.position = [r.position.x, r.position.y, r.position.z]
      if (view.projection) view.send('Cam', [...view.projection, ...view.rotation, ...view.position].join(','))
    },
  })

  // The tracker's row-major pose, as the Found message wants it: a proper rotation, not a mirrored one.
  const posterPose = pose => {
    const m = Array.from(pose)
    const det = m[0] * (m[5] * m[10] - m[6] * m[9]) - m[1] * (m[4] * m[10] - m[6] * m[8]) + m[2] * (m[4] * m[9] - m[5] * m[8])
    if (det < 0) for (const i of [2, 6, 10]) m[i] = -m[i]
    return m.join(',')
  }

  return {createView, pipelineModule, posterPose}
})()
