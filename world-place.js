// Copyright 2026 Wavelaps. All rights reserved.
// Proprietary and confidential: use only with a valid TrakXR licence key.
// No copying, reverse-engineering, or use to build or benchmark a competing product. See LICENSE.
// Markerless tap-to-place: look at the floor, a ring shows where the diorama goes, one tap places it, later taps
// move it, pinch scales, two-finger twist rotates, Reset recenters. Engine wiring is the same as demo-world.js.
// URL flags: ?autostart=1 skips the Start screen, ?autoplace=1 places the scene at the ring as soon as it shows,
// ?hud=1 shows the developer status line and raw errors.
const q = new URLSearchParams(location.search)
const REC = null  // samples record nothing
const SHOW_HUD = q.get('hud') === '1'
const AUTOPLACE = q.get('autoplace') === '1'
const $ = id => document.getElementById(id)
const hud = $('hud'), hint = $('hint'), hintText = $('hint-text'), hintIcon = $('hint-icon')
const startScreen = $('start-screen'), startBtn = $('start'), resetBtn = $('reset')
const errorScreen = $('error-screen'), errorText = $('error-text'), retryBtn = $('retry')
const cam = $('cam')
hud.classList.toggle('hidden', !SHOW_HUD)
const devLog = text => { if (SHOW_HUD) hud.textContent = text }
addEventListener('error', e => devLog('ERR ' + e.message))
addEventListener('unhandledrejection', e => devLog('ERR ' + (e.reason && e.reason.message || e.reason)))

// The forest itself is drawn by Unity (unity/Assets/TrakXR/WorldPlace.cs). The page decides where it goes.
const KIT_SCALE = 0.28, PATCH_R = 1.45

// ---------- placement state ----------
const view = TrakXRUnity.createView()
const clamp = (v, lo, hi) => Math.min(hi, Math.max(lo, v))
const rotate = ([x, y, z, w], [a, b, c]) => { // vector turned by a quaternion
  const tx = 2 * (y * c - z * b), ty = 2 * (z * a - x * c), tz = 2 * (x * b - y * a)
  return [a + w * tx + y * tz - z * ty, b + w * ty + z * tx - x * tz, c + w * tz + x * ty - y * tx]
}
const distance = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2])
const anchor = {pos: [0, 0, 0], turn: 0}
const reticle = {on: false, pos: [0, 0, 0]}

// On-screen sizing. The page sizes things by the camera-space depth of the point they stand on: at depth d the screen
// is 2 * d / P[0] world units wide (P = camera projection, which the engine sets from the camera intrinsics), so
// "a fraction f of the screen width" is depth times a constant.
const SCENE_SCREEN_FRACTION = 0.30          // the forest spans this much of the screen width when placed
const SCENE_SCALE_MIN = 0.15, SCENE_SCALE_MAX = 3 // base scale clamp (1 = patch 0.81 world units across)
const USER_SCALE_MIN = 0.3, USER_SCALE_MAX = 4    // pinch range on top of the base scale
const RING_SCREEN_FRACTION = 0.2            // ring diameter as a fraction of the screen width, at any distance
const RING_R = 0.21
const depthOf = p => { // distance along the view
  const f = rotate(view.rotation, [0, 0, -1]), c = view.position
  return (p[0] - c[0]) * f[0] + (p[1] - c[1]) * f[1] + (p[2] - c[2]) * f[2]
}
const screenWidthAt = p => 2 * Math.max(0.05, depthOf(p)) / view.projection[0]
const sceneDiameter = () => 2 * PATCH_R * KIT_SCALE
let baseScale = 1, userScale = 1
let modelsReady = false

// ---------- friendly messages ----------
const ICONS = {
  phone: '<svg class="sway" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"><rect x="7" y="2.5" width="10" height="19" rx="2.5"/><path d="M11 18.5h2"/></svg>',
  tap: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><circle cx="12" cy="12" r="3.5" fill="currentColor" stroke="none"/><circle cx="12" cy="12" r="8"/></svg>',
  pinch: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"><path d="M5 5l5 5M19 19l-5-5M5 5v4M5 5h4M19 19v-4M19 19h-4"/></svg>',
}
const HINTS = {
  scan: ['phone', 'Move your phone slowly to scan the floor'],
  tap: ['tap', 'Tap to place'],
  gestures: ['pinch', 'Pinch to resize · twist to rotate'],
  lost: ['phone', 'Move slowly to find the floor again'],
}
let hintState = null
const setHint = state => {
  if (state === hintState) return
  hintState = state
  if (!state) return hint.classList.add('off')
  const [icon, text] = HINTS[state]
  hintIcon.innerHTML = ICONS[icon]; hintText.textContent = text
  hint.classList.remove('off')
}

const ERRORS = {
  denied: 'Camera access is blocked. Allow the camera for this page, then tap Retry.',
  nocamera: 'No camera was found on this device.',
  camera: 'The camera could not start. Close other apps that use it, then tap Retry.',
  motion: 'Motion access is needed to track the floor. Allow it, then tap Retry.',
  unsupported: 'This demo needs a phone or tablet. Open this link on your phone.',
  scene: 'The scene could not load. Check your connection, then tap Retry.',
  other: 'Something went wrong starting the camera. Tap Retry.',
}
let failed = null
const showError = (kind, raw, text) => {
  if (raw) console.warn('[world-place]', kind, raw)
  devLog('ERR ' + kind + (raw ? ': ' + (raw.message || raw) : ''))
  failed = kind
  if (REC) REC.event('error', kind + (raw ? ': ' + (raw.message || raw) : ''))
  setHint(null)
  L.hide()
  startScreen.classList.add('hidden')
  errorText.textContent = ERRORS[kind] || text || ERRORS.other
  errorScreen.classList.remove('hidden')
}
const errorKind = e => {
  const m = String(e && (e.message || e)) + ' ' + String(e && e.cause && (e.cause.message || e.cause))
  if (/phone or tablet|compatib|unsupported|not supported|browser/i.test(m)) return 'unsupported'
  if (/NotAllowed|denied|DENY_CAMERA/i.test(m)) return 'denied'
  if (/orientation|motion/i.test(m)) return 'motion'
  if (/NotFound|NO_CAMERA/i.test(m)) return 'nocamera'
  return 'other'
}

// One loader (loader.js) for the engine and the Unity build (the forest is in it): Start goes live when both are in,
// and a status pill stays up after the tap until the first tracked frame. The SDK's errors come to showError too.
const SDK_KIND = {'camera-denied': 'denied', 'no-camera': 'nocamera', 'motion-denied': 'motion', assets: 'scene'}
const L = DemoLoader({start: startBtn, onError: (reason, text, raw) => showError(SDK_KIND[reason] || reason, raw, text)})
const unity = L.track('unity', view.ready.then(() => { modelsReady = true }), 3)
view.onProgress = f => unity.progress(f)
L.track('engine', window.trakxrReady.then(t => t.slam()), 3, 'engine')

// Licence: the SDK (TrakXR.init in world-place.html) attaches the tracker Wasm to its session token and sets
// window.SLAM once the tracking Wasm is loaded.

// Everything Unity needs for this frame: ring on, ring x y z, ring scale, placed, x y z, turn, scale.
const draw = () => {
  if (!modelsReady || !view.projection) return
  const ring = reticle.on ? RING_SCREEN_FRACTION * screenWidthAt(reticle.pos) / (2 * RING_R) : 1
  view.send('World', [+reticle.on, ...reticle.pos, ring, +placed, ...anchor.pos, anchor.turn, baseScale * userScale].join(','))
}

// ---------- tracking state and placement ----------
const SETTLE_S = 1.5 // tracking must be NORMAL this long before the ring shows
let started = false, placed = false, running = false, lastHit = '-', ringHit = null
let tracking = '-', normalSince = null, lostSince = 0, everNormal = false, gestureHintUntil = 0
let sessionStart = 0, modelsReadyAt = 0 // recording clocks: session start and when the diorama models finished loading

const setTracking = status => {
  if (status === tracking) return
  tracking = status
  if (REC) REC.event('tracking', status)
  if (status === 'NORMAL') { normalSince = performance.now() / 1000; everNormal = true } else { normalSince = null; lostSince = performance.now() / 1000 }
}
const settled = () => normalSince !== null && performance.now() / 1000 - normalSince >= SETTLE_S
const lost = () => everNormal && tracking !== 'NORMAL' && performance.now() / 1000 - lostSince > 0.7 // ignore short blips

const floorHit = (nx, ny) => { // normalized 0..1 screen coordinates; the engine's floor is y = 0
  const P = view.projection, c = view.position
  const d = rotate(view.rotation, [(nx * 2 - 1 + P[8]) / P[0], (1 - ny * 2 + P[9]) / P[5], -1])
  const t = d[1] ? -c[1] / d[1] : -1
  return t >= 0 && t * Math.hypot(...d) < 12 ? [c[0] + d[0] * t, 0, c[2] + d[2] * t] : null
}

// What the finger is on: the engine's hit test (the real floor, table, bed or other flat surface its map shows, else
// its ground plane y = 0, same as floorHit). The type only goes to the log.
const hitAt = (nx, ny) => {
  const xr = window.SLAM && SLAM.XrController
  const hit = xr && xr.hitTest ? xr.hitTest(nx, ny) : null
  if (!hit) {
    const p = floorHit(nx, ny)
    return p && {p, type: 'ground'}
  }
  const p = [hit.position.x, hit.position.y, hit.position.z]
  return distance(p, view.position) < 12 ? {p, type: hit.type, distance: hit.distance} : null
}

const placeAt = p => { // first placement and every move: size from the distance, pinch factor kept on top
  anchor.pos = [...p]
  baseScale = clamp(SCENE_SCREEN_FRACTION * screenWidthAt(anchor.pos) / sceneDiameter(), SCENE_SCALE_MIN, SCENE_SCALE_MAX)
  if (!placed) {
    placed = true; reticle.on = false
    gestureHintUntil = performance.now() + 4000
    resetBtn.classList.remove('hidden')
  }
}

const onTap = (nx, ny) => {
  if (!started || !view.projection || failed) return
  // The first placement puts the scene exactly where the ring is shown, wherever the finger lands. No ring yet means
  // the tap does nothing and nothing is queued, so the scan hint stays. Later taps move the scene to the finger.
  if (!placed) {
    if (!reticle.on) return
    lastHit = ringHit ? ringHit.type : 'ring'
    console.log(`[world-place] first tap -> ring ${lastHit} y ${reticle.pos[1].toFixed(3)}`)
    placeAt(reticle.pos)
    return
  }
  const hit = hitAt(nx, ny)
  if (!hit) return
  console.log(`[world-place] tap ${nx.toFixed(3)} ${ny.toFixed(3)} -> ${hit.type} y ${hit.p[1].toFixed(3)}`)
  lastHit = hit.type
  placeAt(hit.p)
}

// Called every frame: the ring, the hint sequence and the developer status line.
const updateUi = () => {
  if (!placed && started && view.projection) {
    const hit = modelsReady && settled() ? hitAt(0.5, 0.5) : null
    const p = hit && hit.p
    reticle.on = !!p
    ringHit = hit
    if (p) {
      reticle.pos = [...p]
      if (AUTOPLACE) placeAt(p)
    }
  }
  if (failed || !running) setHint(null)
  else if (lost()) setHint('lost')
  else if (placed) setHint(performance.now() < gestureHintUntil ? 'gestures' : null)
  else setHint(reticle.on ? 'tap' : 'scan')
  if (SHOW_HUD) {
    const w = placed ? sceneDiameter() * baseScale * userScale / screenWidthAt(anchor.pos) : 0
    devLog(`tracking ${tracking}` +
      (placed ? `\nbase ${baseScale.toFixed(2)} × pinch ${userScale.toFixed(2)} · forest ${(w * 100).toFixed(0)}% of screen width · on ${lastHit}` : ''))
  }
}

// ---------- gestures ----------
const pointers = new Map()
let tapStart = null, twoStart = null
const twoFingers = () => {
  const [a, b] = [...pointers.values()]
  return {dist: Math.hypot(b.x - a.x, b.y - a.y), angle: Math.atan2(b.y - a.y, b.x - a.x)}
}
cam.addEventListener('pointerdown', e => {
  pointers.set(e.pointerId, {x: e.clientX, y: e.clientY})
  if (pointers.size === 1) tapStart = {id: e.pointerId, x: e.clientX, y: e.clientY, t: performance.now()}
  else {
    tapStart = null
    if (pointers.size === 2) twoStart = {...twoFingers(), scale: userScale, rot: anchor.turn}
  }
})
cam.addEventListener('pointermove', e => {
  if (!pointers.has(e.pointerId)) return
  pointers.set(e.pointerId, {x: e.clientX, y: e.clientY})
  if (tapStart && Math.hypot(e.clientX - tapStart.x, e.clientY - tapStart.y) > 14) tapStart = null
  if (twoStart && pointers.size === 2 && placed) {
    const {dist, angle} = twoFingers()
    userScale = clamp(twoStart.scale * dist / twoStart.dist, USER_SCALE_MIN, USER_SCALE_MAX)
    anchor.turn = twoStart.rot - (angle - twoStart.angle) // clockwise twist on screen turns the scene clockwise
  }
})
const pointerEnd = e => {
  if (tapStart && tapStart.id === e.pointerId && performance.now() - tapStart.t < 500) {
    const touchMs = sessionStart ? tapStart.t - sessionStart : performance.now()
    onTap(e.clientX / innerWidth, e.clientY / innerHeight, touchMs)
  }
  tapStart = null
  pointers.delete(e.pointerId)
  if (pointers.size < 2) twoStart = null
}
cam.addEventListener('pointerup', pointerEnd)
cam.addEventListener('pointercancel', e => { tapStart = null; pointerEnd(e) })
cam.addEventListener('wheel', e => { // desktop: wheel scales, shift+wheel rotates
  if (!placed) return
  e.preventDefault()
  if (e.shiftKey) anchor.turn += e.deltaY * 0.003
  else { userScale = clamp(userScale * Math.exp(-e.deltaY * 0.0015), USER_SCALE_MIN, USER_SCALE_MAX) }
}, {passive: false})

const unplace = () => {
  placed = false
  userScale = 1; anchor.turn = 0 // the next placement sets the distance-based size again
  resetBtn.classList.add('hidden')
}

// Small read-only hook so headless checks can see where the scene actually landed.
window.__worldPlace = {
  get placed() { return placed },
  get anchorPos() { return anchor.pos },
  get reticleVisible() { return reticle.on },
  get reticlePos() { return reticle.pos },
}

// ---------- engine path (same calls as demo-world.js) ----------
const sceneModule = () => {
  return {
    name: 'diorama',
    onStart: () => {
      started = true
      view.position = [0, 2, 0]
      SLAM.XrController.updateCameraProjectionMatrix({origin: {x: 0, y: 2, z: 0}, facing: {w: 1, x: 0, y: 0, z: 0}})
      if (REC) REC.start({engine: 'SLAM ' + (SLAM.version ? SLAM.version() : '?')})
      sessionStart = performance.now()
    },
    onCameraStatusChange: ({status, reason}) => {
      devLog('camera ' + status + (reason ? ' ' + reason : ''))
      if (status !== 'failed') return
      showError(reason === 'DENY_CAMERA' ? 'denied' : reason === 'NO_CAMERA' ? 'nocamera' : 'camera', reason)
    },
    onException: e => showError(errorKind(e), e),
    onUpdate: ({processCpuResult}) => {
      const r = processCpuResult && processCpuResult.reality
      if (r && r.trackingStatus) setTracking(r.trackingStatus)
      if (REC) REC.frame(tracking, view)
      updateUi()
      draw()
    },
  }
}

const startEngine = () => {
  if (!window.isSecureContext || !navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) return showError('unsupported')
  if (!window.SLAM) return void window.addEventListener('slamloaded', startEngine, {once: true})
  try {
    // Nothing awaited before run (the loader made sure the engine and Unity are in): the camera is asked for inside the tap.
    SLAM.addCameraPipelineModules([
      SLAM.FullWindowCanvas.pipelineModule(),
      SLAM.GlTextureRenderer.pipelineModule(),
      TrakXRUnity.pipelineModule(view),
      SLAM.XrController.pipelineModule(),
      sceneModule(),
    ])
    SLAM.run({canvas: cam})
  } catch (e) { showError(errorKind(e), e) }
}

// ---------- start, retry, reset ----------
const go = () => {
  running = true
  startScreen.classList.add('fade')
  setTimeout(() => startScreen.classList.add('hidden'), 400)
  L.started()
  startEngine()
}
retryBtn.onclick = () => {
  // Camera trouble: run again in this tap. Anything that failed to load: a fresh page.
  if (!['denied', 'camera', 'motion', 'other'].includes(failed) || !window.SLAM) return location.reload()
  failed = null
  errorScreen.classList.add('hidden')
  try { SLAM.stop(); SLAM.clearCameraPipelineModules() } catch (e) { console.warn('[world-place] stop', e) }
  L.reset(); L.started()
  startEngine()
}
resetBtn.onclick = () => {
  SLAM.XrController.recenter()
  if (REC) REC.event('reset')
  unplace()
}
startBtn.onclick = go
if (q.get('autostart') === '1') L.ready.then(go)
