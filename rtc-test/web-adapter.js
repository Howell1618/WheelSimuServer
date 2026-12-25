/* Browser adapter for the original 7.0.2.21 Game class. */
(() => {
  'use strict'
  const canvas = document.getElementById('wheel')
  const el = id => document.getElementById(id)
  const dialog = el('rtc-dialog'), button = el('rtc-button'), hint = el('rtc-hint')
  const input = el('pc-code'), reply = el('reply')
  try { localStorage.removeItem('wheelsimu-bridge') } catch (_) {}
  const toast = document.getElementById('toast')
  const callbacks = { orientation: new Set() }
  const listeners = { start: [], move: [], end: [], cancel: [], hide: [], show: [], resize: [] }
  const permissionPromises = {}
  let toastTimer
  let game
  const getSafe = () => {
    const style = getComputedStyle(document.getElementById('safe-area'))
    const px = name => parseFloat(style.getPropertyValue('padding-' + name)) || 0
    return { left: px('left'), top: px('top'), right: innerWidth - px('right'), bottom: innerHeight - px('bottom') }
  }
  const emit = (kind, value) => listeners[kind].forEach(fn => fn(value))
  const report = message => {
    toast.textContent = message
    toast.style.display = 'block'
    clearTimeout(toastTimer)
    toastTimer = setTimeout(() => { toast.style.display = 'none' }, 3000)
  }
const makePeer = () => new RTCPeerConnection({ iceServers: [] })
async function localCode(pc, description) {
  await pc.setLocalDescription(description)
  if (pc.iceGatheringState !== 'complete') await new Promise(resolve => {
    const finish = () => { clearTimeout(timer); pc.onicegatheringstatechange = null; resolve() }
    const timer = setTimeout(finish, 5000)
    pc.onicegatheringstatechange = () => { if (pc.iceGatheringState === 'complete') finish() }
  })
  const d = pc.localDescription
  if (!d) throw Error('配对已取消')
  return (d.type === 'offer' ? 'WS1.' : 'WS2.') + btoa(d.sdp)
}
function remoteCode(value, type) {
  const raw = value.replace(/\s/g, '')
  if (raw.length > 64000 || !raw.startsWith(type === 'offer' ? 'WS1.' : 'WS2.')) throw Error('请粘贴正确的配对文本')
  const sdp = atob(raw.slice(4))
  if (!/^m=application /m.test(sdp) || /^m=(?!application )/m.test(sdp)) throw Error('配对格式无效')
  return { type, sdp }
}
  let peer, channel, active, counter = 0
  const paired = () => channel?.readyState === 'open'
  function updatePairing() {
    button.textContent = paired() ? 'WebRTC ✓' : 'WebRTC 配对'
    el('unpair').hidden = !peer
    el('generate').disabled = !!peer
    input.disabled = !!peer
    el('copy').hidden = el('reply-label').hidden = !reply.value
  }
  function unpair(reason) {
    const old = peer, session = active
    active = peer = channel = null
    if (old) old.close()
    if (session) session.fail()
    reply.value = input.value = ''
    hint.textContent = reason
    updatePairing()
  }
  const pair = () => { updatePairing(); if (!dialog.open) dialog.showModal() }
  button.onclick = pair
  el('dismiss').onclick = () => dialog.close()
  el('unpair').onclick = () => unpair('已解除配对，请在电脑上重新生成文本。')
  el('generate').onclick = async () => {
    if (peer) return
    let pc
    try {
      const offer = remoteCode(input.value,'offer')
      pc = peer = makePeer()
      updatePairing()
      hint.textContent = '正在生成回复…'
      pc.oniceconnectionstatechange = () => {
        if (pc === peer && pc.iceConnectionState === 'failed') unpair('无法直连，请检查局域网权限、网络隔离和电脑防火墙后重新配对。')
      }
      pc.ondatachannel = e => {
        const ch = e.channel
        if (pc !== peer || channel || ch.label !== 'wheel-v1' || ch.ordered || ch.maxRetransmits !== 0) { ch.close(); return }
        channel = ch
        const ready = () => {
          if (peer !== pc || channel !== ch) return
          input.value = reply.value = ''
          hint.textContent = '已配对。进入驾驶界面，点连接开始控制。'
          updatePairing()
        }
        ch.onopen = ready
        if (paired()) ready()
        ch.onclose = ch.onerror = () => { if (pc === peer) unpair('已断开，请重新配对。') }
        ch.onmessage = e => {
          const s = active
          if (pc === peer && s && typeof e.data === 'string' && e.data.startsWith(s.prefix)) s.receive(e.data.slice(s.prefix.length))
        }
      }
      await pc.setRemoteDescription(offer)
      const code = await localCode(pc, await pc.createAnswer())
      if (pc !== peer) return
      reply.value = code
      hint.textContent = '请将完整回复复制给电脑。'
      updatePairing()
    } catch(e) {
      if (!pc || pc === peer) unpair('配对失败，请检查电脑文本是否完整。' + e.message)
    }
  }
  el('copy').onclick = async () => {
    try { await navigator.clipboard.writeText(reply.value); hint.textContent = '已复制，请发给电脑。' }
    catch (_) { reply.focus(); reply.select(); hint.textContent = '请手动复制已选中的文本。' }
  }
  function openRTC(receive, fail) {
    if (!paired() || active) throw Error('WebRTC not ready')
    const s = active = { prefix: (++counter) + ':', receive, fail }
    let serial = 0
    const send = data => {
      if (active !== s || !paired()) throw Error('Data channel closed')
      if (channel.bufferedAmount > 4096 && data !== 'STOP') return
      channel.send(s.prefix + (++serial) + ':' + data)
    }
    return { write: send, close() {
      if (active !== s) return
      try { send('STOP') } catch (_) {}
      active = null
    } }
  }
  document.getElementById('exit-reopen').addEventListener('click', () => {
    document.getElementById('exit-screen').hidden = true
  })
  // iPhone keeps a portrait viewport under rotation lock. Present the
  // controller landscape with the phone's top edge pointing left.
  const virtualLandscape = () => innerHeight > innerWidth
  const installed = () => navigator.standalone === true ||
    matchMedia('(display-mode: standalone)').matches ||
    matchMedia('(display-mode: fullscreen)').matches
  function reservedTop() {
    if (!virtualLandscape() || !installed()) return 0
    // Current iOS web apps can place the viewport below the status bar while
    // reporting a zero safe-area top inset. Mirror that reserved strip below.
    const safeTop = getComputedStyle(document.getElementById('safe-area')).paddingTop
    if (parseFloat(safeTop) > 0) return 0
    return Math.min(96, Math.max(0, screen.height - innerHeight))
  }
  const landscapeWidth = () => innerHeight - reservedTop()
  function layout() {
    const portrait = virtualLandscape()
    document.body.classList.toggle('virtual-landscape-left', portrait)
    document.body.style.setProperty('--wheel-landscape-width', landscapeWidth() + 'px')
    canvas.style.width = (portrait ? landscapeWidth() : innerWidth) + 'px'
    canvas.style.height = (portrait ? innerWidth : innerHeight) + 'px'
    canvas.style.left = portrait ? innerWidth + 'px' : '0'
    canvas.style.top = '0'
  }
  layout()
  const touch = event => {
    const point = virtualLandscape()
      ? { clientX: event.clientY, clientY: innerWidth - event.clientX }
      : { clientX: event.clientX, clientY: event.clientY }
    const changed = { identifier: event.pointerId, ...point }
    return { changedTouches: [changed],
      touches: event.type === 'pointerup' || event.type === 'pointercancel' ? [] : [changed] }
  }
  for (const [type, name] of [['pointerdown', 'start'], ['pointermove', 'move'], ['pointerup', 'end'], ['pointercancel', 'cancel']]) {
    canvas.addEventListener(type, event => {
      event.preventDefault()
      if (type === 'pointerdown') canvas.setPointerCapture(event.pointerId)
      emit(name, touch(event))
      requestAnimationFrame(() => document.body.classList.toggle('driving', game && game.page === 'drive'))
    }, { passive: false })
  }
  canvas.addEventListener('contextmenu', event => event.preventDefault())
  document.addEventListener('gesturestart', event => event.preventDefault(), { passive: false })
  document.addEventListener('visibilitychange', () => emit(document.hidden ? 'hide' : 'show'))
  addEventListener('resize', () => { layout(); emit('resize') })
  async function sensorPermission(type) {
    if (!isSecureContext) throw Error('传感器需要 HTTPS')
    if (!permissionPromises[type]) {
      const Device = window.DeviceOrientationEvent
      if (!Device) throw Error('此浏览器没有运动传感器')
      permissionPromises[type] = typeof Device.requestPermission === 'function'
        ? Device.requestPermission().then(value => { if (value !== 'granted') throw Error('未授权运动传感器') })
        : Promise.resolve()
    }
    return permissionPromises[type]
  }
  function start(type, options) {
    sensorPermission(type).then(() => options.success && options.success({ errMsg: 'sensor:ok' }))
      .catch(error => { permissionPromises[type] = null; options.fail && options.fail({ errMsg: String(error.message || error) }); report(String(error.message || error)) })
  }
  function stop(options) { options.success && options.success({ errMsg: 'sensor:ok' }) }
  addEventListener('deviceorientation', event => {
    if (Number.isFinite(event.beta) && Number.isFinite(event.gamma)) {
      callbacks.orientation.forEach(fn => fn({ beta: event.beta, gamma: event.gamma }))
    }
  })
  const api = {
    createCanvas: () => canvas,
    createImage: () => new Image(),
    getWindowInfo: () => ({
      windowWidth: virtualLandscape() ? landscapeWidth() : innerWidth,
      windowHeight: virtualLandscape() ? innerWidth : innerHeight,
      pixelRatio: devicePixelRatio || 1,
      safeArea: virtualLandscape() ? null : getSafe()
    }),
    getAppBaseInfo: () => ({ language: navigator.language }),
    getStorageSync: key => { try { return JSON.parse(localStorage.getItem(key)) } catch (_) { return null } },
    setStorageSync: (key, value) => localStorage.setItem(key, JSON.stringify(value)),
    showToast: ({ title }) => report(title),
    showModal: ({ title, content }) => alert(title + '\n\n' + content),
    setKeepScreenOn: () => {},
    setPreferredFramesPerSecond: () => {},
    vibrateShort: () => { if (navigator.vibrate) navigator.vibrate(20) },
    exitMiniProgram: () => {
      // Game.exit() has already disconnected the PC and stopped sensors.
      // iOS Home Screen web apps cannot programmatically terminate their window.
      unpair('')
      document.getElementById('exit-screen').hidden = false
    },
    pair, paired, openRTC,
    onTouchStart: fn => listeners.start.push(fn), onTouchMove: fn => listeners.move.push(fn),
    onTouchEnd: fn => listeners.end.push(fn), onTouchCancel: fn => listeners.cancel.push(fn),
    onHide: fn => listeners.hide.push(fn), onShow: fn => listeners.show.push(fn),
    onWindowResize: fn => listeners.resize.push(fn),
    startDeviceMotionListening: options => start('orientation', options), stopDeviceMotionListening: stop,
    onDeviceMotionChange: fn => callbacks.orientation.add(fn), offDeviceMotionChange: fn => callbacks.orientation.delete(fn),
    onKeyboardConfirm: fn => { api.keyboardConfirm = fn }, onKeyboardComplete: fn => { api.keyboardComplete = fn },
    offKeyboardConfirm: () => { api.keyboardConfirm = null }, offKeyboardComplete: () => { api.keyboardComplete = null },
    showKeyboard: ({ defaultValue, maxLength }) => {
      const value = prompt('请输入', defaultValue)
      if (value !== null && api.keyboardConfirm) api.keyboardConfirm({ value: value.slice(0, maxLength) })
      else if (api.keyboardComplete) api.keyboardComplete()
    },
    hideKeyboard: () => {}
  }
  const Game = window.WheelSimuGame
  game = new Game(api)
  window.wheelSimu = game // Exposed for local diagnostics.
  if ('serviceWorker' in navigator) navigator.serviceWorker.register('./sw.js').catch(console.warn)
})()
