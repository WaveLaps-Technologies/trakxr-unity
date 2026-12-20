// Self-check: every Build file the pages load is in the repo, and no real key was committed.
import assert from 'node:assert'
import fs from 'node:fs'

const read = f => fs.readFileSync(new URL(f, import.meta.url), 'utf8')
const files = [...read('trakxr-unity.js').matchAll(/Build\/[\w.-]+/g)].map(m => m[0])
assert(files.length === 3, 'expected 3 build files in trakxr-unity.js')
for (const f of [...files, 'Build/unity-build.loader.js']) assert(fs.statSync(new URL(f, import.meta.url)).size > 0, f)
for (const page of ['landing.html', 'marker-video.html', 'marker-business-card.html', 'world-place.html'])
  assert(read(page).includes("apiKey: 'YOUR_API_KEY'"), `${page}: apiKey line`)
console.log('ok')
