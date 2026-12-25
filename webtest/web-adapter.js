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
  // Store a non-exportable HMAC key per LAN address, never a camera frame or SDP.
  let stream, scanRound = 0, busy = false, driveReady = null
  const saved = el('rtc-saved')
  const memory = new Map()
  let listRound = 0
  function renderDevice(entry, box) {
    if (!privateIP(entry.ip)) return
    const row = document.createElement('div')
    const connect = document.createElement('button'), forget = document.createElement('button')
    connect.textContent = '连接 · ' + entry.ip
    connect.onclick = () => { stopScan(); linkPC(entry) }
    forget.textContent = '移除'
    forget.onclick = async () => {
      if (!confirm('移除 ' + entry.ip + '？重新添加需要扫码。')) return
      try { await devices('delete',entry.ip) } catch (_) { hint.textContent='本机存储不可用' }
      memory.delete(entry.ip)
      clearGuide()
      saved.textContent=''
      showDevices()
    }
    row.append(connect,forget)
    box.append(row)
  }
  const textBytes = new TextEncoder()
  const hex = data => Array.from(new Uint8Array(data), b => b.toString(16).padStart(2,'0')).join('')
  const privateIP = ip => /^(?:10\.\d{1,3}|192\.168|172\.(?:1[6-9]|2\d|3[01]))\.\d{1,3}\.\d{1,3}$/.test(ip) &&
    ip.split('.').every(o => String(+o) === o && +o < 256)
  function devices(op, arg) {
    return new Promise((resolve,reject) => {
      const req = indexedDB.open('wheelsimu-paired-v1',1)
      req.onupgradeneeded = () => req.result.createObjectStore('pc',{keyPath:'ip'})
      req.onerror = () => reject(req.error)
      req.onsuccess = () => {
        const db = req.result
        const tx = db.transaction('pc',op === 'getAll' ? 'readonly' : 'readwrite')
        const table = tx.objectStore('pc')
        const result = op === 'getAll' ? table.getAll() : table[op](arg)
        tx.oncomplete = () => { db.close(); resolve(result.result) }
        tx.onabort = () => { db.close(); reject(tx.error) }
      }
    })
  }
  async function showDevices() {
    const round = ++listRound
    const box = el('devices')
    box.replaceChildren()
    if (peer || busy) return
    let all = []
    try { all = await devices('getAll') } catch (_) { saved.textContent='本机存储不可用，仅本次有效。' }
    if (round !== listRound || peer || busy) return
    const entries = new Map(all.map(d=>[d.ip,d]))
    memory.forEach((d,ip)=>entries.set(ip,d))
    for(const entry of entries.values()) renderDevice(entry,box)
  }
  let certificateDevice = null
  const certBox = el('cert-guide')
  function clearGuide() {
    certificateDevice = null
    certBox.hidden = true
    el('cert-files').hidden = el('cert-links').hidden = true
    el('verified').checked = false
    for (const id of ['cer','profile']) {
      const link = el(id)
      if (link.hasAttribute('href')) URL.revokeObjectURL(link.href)
      link.removeAttribute('href')
    }
  }
  function decodeCert(value,ip) {
    if (!value || value.length>2300 || !/^[A-Za-z0-9+/]+={0,2}$/.test(value)) return null
    try {
      const binary=atob(value)
      const bytes=Uint8Array.from(binary,c=>c.charCodeAt(0))
      if (bytes.length<450 || bytes[0]!==48 || bytes[1]!==130 ||
          bytes.length!==4+bytes[2]*256+bytes[3] || !binary.includes('WheelSimu '+ip+' ')) return null
      return bytes
    } catch (_) {return null}
  }
  function profileXML(ip,cert,hash) {
    const id = 'app.wheelsimu.local.ca.'+hash.slice(0,24)
    const name = 'WheelSimu '+ip
    const uuid = () => crypto.randomUUID()
    return `<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>PayloadType</key><string>Configuration</string>
<key>PayloadVersion</key><integer>1</integer>
<key>PayloadIdentifier</key><string>${id}</string>
<key>PayloadUUID</key><string>${uuid()}</string>
<key>PayloadDisplayName</key><string>${name}</string>
<key>PayloadDescription</key><string>WheelSimu 局域网配对根证书 · 核对码 ${hash.slice(0,16)}</string>
<key>PayloadContent</key><array><dict>
<key>PayloadType</key><string>com.apple.security.root</string>
<key>PayloadVersion</key><integer>1</integer>
<key>PayloadIdentifier</key><string>${id}.root</string>
<key>PayloadUUID</key><string>${uuid()}</string>
<key>PayloadDisplayName</key><string>${name}</string>
<key>PayloadCertificateFileName</key><string>WheelSimu-${ip}.cer</string>
<key>PayloadContent</key><data>${cert}</data>
</dict></array></dict></plist>`
  }
  async function showGuide(device) {
    clearGuide()
    certificateDevice=device
    certBox.hidden=false
    dialog.scrollTop=0
    const bytes=decodeCert(device.cert,device.ip)
    el('cert-help').textContent = bytes ?
      '已从二维码收到公有证书。首次使用请核对电脑上的 16 位核对码。若已信任这张证书，无需重复安装。' :
      '此记录未包含证书。请用电脑端 7.0.1.11 或更新版重新扫码，或从电脑导出 .cer。'
    if(!bytes) return
    const hash=hex(await crypto.subtle.digest('SHA-256',bytes)).toUpperCase()
    if(certificateDevice!==device) return
    el('fingerprint').textContent=hash
    el('cert-code').textContent=hash.slice(0,16)
    el('cert-files').hidden=false
    const download=(id,type,ext,data)=>{
      const a=el(id)
      a.download='WheelSimu-'+device.ip+'.'+ext
      a.href=URL.createObjectURL(new Blob([data],{type}))
    }
    download('cer','application/x-x509-ca-cert','cer',bytes)
    el('profile').hidden = !crypto.randomUUID
    if(crypto.randomUUID)download('profile','application/x-apple-aspen-config','mobileconfig',profileXML(device.ip,device.cert,hash))
  }
  el('verified').onchange=()=>{el('cert-links').hidden=!el('verified').checked}
  el('cert-retry').onclick=()=>{if(certificateDevice)linkPC(certificateDevice)}
  async function exchange(device, request) {
    if (!privateIP(device.ip)) throw Error('仅支持局域网地址')
    const tag = hex(await crypto.subtle.sign('HMAC', device.key, textBytes.encode(request)))
    const controller = new AbortController()
    const timer = setTimeout(() => controller.abort(), 9000)
    try {
      const result = await fetch('https://' + device.ip + ':5053/pair', {
        method:'POST', credentials:'omit', cache:'no-store', redirect:'error',
        referrerPolicy:'no-referrer', signal:controller.signal, body:request+'|'+tag
      })
      if (!result.ok) throw Error()
      return await result.text()
    } catch (_) { throw Object.assign(Error('未连通 HTTPS · ' + device.ip + ':5053。请打开 WebRTC 配对查看证书和网络设置。'),{httpsFailed:true}) }
    finally { clearTimeout(timer) }
  }
  let recentIP = ''
  try { recentIP = localStorage.getItem('wheel-last-pc') || '' } catch (_) {}
  async function ensurePC(valid) {
    if (!paired() && !busy && !peer) {
      const entries = new Map()
      let failed = false
      try {
        for (const d of await devices('getAll')) if (privateIP(d.ip)) entries.set(d.ip,d)
      } catch (_) { failed = true }
      memory.forEach((d,ip)=>entries.set(ip,d))
      if (!valid()) return false
      const chosen = entries.get(recentIP) || (entries.size === 1 && entries.values().next().value)
      if (!chosen) {
        if (failed) throw Error('读取已保存电脑失败，请在设置中检查配对。')
        hint.textContent = entries.size ? '请选择要连接的电脑。' : '尚未保存电脑，请先扫描电脑二维码。'
        pair()
        return false
      }
      await linkPC(chosen)
    }
    const until = Date.now()+19000
    while (valid() && !paired() && (busy || peer) && Date.now()<until) {
      await new Promise(resolve=>setTimeout(resolve,80))
    }
    if (!valid()) return false
    if (!paired()) throw Error(hint.textContent || '电脑未连接，请检查电脑端 WebRTC。')
    for(let i=0; i<8 && driveReady===null && valid(); i++) await new Promise(resolve=>setTimeout(resolve,50))
    if (driveReady===false) throw Error('手机已配对，请先在电脑主窗口点「开始」，再点连接。')
    return valid() && paired()
  }
  async function linkPC(device) {
    if (busy || peer) return
    recentIP = device.ip
    try { localStorage.setItem('wheel-last-pc',recentIP) } catch (_) {}
    clearGuide()
    busy = true
    updatePairing()
    saved.textContent = (memory.has(device.ip) ? '仅本次记住 · ' : '已保存 · ') + device.ip
    hint.textContent = '1/3 正在访问电脑 HTTPS 5053…'
    dialog.scrollTop=0
    try {
      const result = await exchange(device,'get|'+hex(crypto.getRandomValues(new Uint8Array(16))))
      if (result === 'invalid') throw Error('密钥已失效，请移除旧绑定并重新扫码。')
      if (result === 'busy') throw Error('电脑暂不可用，请先在电脑端点「刷新连接」。')
      const [ticket,offer] = result.split('|')
      if (!/^[a-f0-9]{32}$/.test(ticket) || !offer?.startsWith('WS1.')) throw Error('电脑回复无效')
      hint.textContent='2/3 电脑验证成功，交换连接信息…'
      input.value = offer
      const code = await answerOffer(true,device.ip)
      if (!code || !peer) return
      const pc = peer
      if (await exchange(device,'put|'+ticket+'|'+code) !== 'ok') throw Error('配对已过期，请重新连接。')
      if (peer === pc && !paired()) hint.textContent = '3/3 已交换信息，正在建立 WebRTC 直连…'
      setTimeout(() => {if (peer === pc && !paired()) unpair('已通过密钥验证，但 WebRTC 直连超时。请刷新电脑端连接并检查防火墙或 Wi-Fi 隔离。')},18000)
    } catch (e) {
      if (!paired()) {
        unpair(e.httpsFailed && dialog.open ? '未连通 HTTPS · '+device.ip+':5053' : e.message)
        if(e.httpsFailed) await showGuide(device)
      }
    }
    finally { busy = false; updatePairing() }
  }
  function stopScan() {
    scanRound++
    if (stream) stream.getTracks().forEach(t=>t.stop())
    stream = null
    el('camera').srcObject = null
    el('camera').hidden = true
    el('scan').textContent = '扫描电脑二维码'
  }
  dialog.addEventListener('close',stopScan)
  document.addEventListener('visibilitychange',()=>{ if(document.hidden) stopScan() })
  el('scan').onclick = async () => {
    if (stream) { stopScan(); return }
    clearGuide()
    const round = ++scanRound
    const video = el('camera')
    try {
      hint.textContent = '请允许相机访问，并对准电脑的配对二维码。'
      const cam = await navigator.mediaDevices.getUserMedia({video:{facingMode:{ideal:'environment'},width:{ideal:1920},height:{ideal:1080}},audio:false})
      if (round !== scanRound || peer || !dialog.open) {cam.getTracks().forEach(t=>t.stop());return}
      stream = cam
      video.srcObject = cam
      video.hidden = false
      el('scan').textContent = '停止扫描'
      await video.play()
      const canvas = document.createElement('canvas'), ctx = canvas.getContext('2d',{willReadFrequently:true})
      let frame=0
      while (stream && round === scanRound) {
        const side = Math.min(video.videoWidth, video.videoHeight)
        if (side > 0) {
          const dim = canvas.width = canvas.height = [Math.min(side,960),720,625,845,605,750][frame++%6]
          ctx.drawImage(video,(video.videoWidth-side)/2,(video.videoHeight-side)/2,side,side,0,0,dim,dim)
          const decoded = jsQR(ctx.getImageData(0,0,dim,dim).data,dim,dim,{inversionAttempts:'dontInvert'})
          if (decoded) {
            const [kind,ip,secret,cert,extra] = decoded.data.split('|')
            if (!((kind==='WHEEL1' && cert===undefined) || (kind==='WHEEL2' && decodeCert(cert,ip))) || !privateIP(ip || '') || !/^[a-f0-9]{64}$/.test(secret) || extra !== undefined) {
              hint.textContent = '这不是盘魔电脑端的配对二维码。'
            } else {
              stopScan()
              dialog.scrollTop=0
              saved.textContent = '已识别 · '+ip
              hint.textContent = '正在保存电脑…'
              try {
              const raw = Uint8Array.from(secret.match(/../g),s=>parseInt(s,16))
              const key = await crypto.subtle.importKey('raw',raw,{name:'HMAC',hash:'SHA-256'},false,['sign'])
              const entry = {ip,key,cert}
              try {
                await devices('put',entry)
                memory.delete(ip)
              } catch (_) { memory.set(ip,entry) }
              await linkPC(entry)
              } catch (err) {
                hint.textContent = '处理配对密钥失败 · ' + err.message
                updatePairing()
              }
              return
            }
          }
        }
        await new Promise(resolve=>setTimeout(resolve,150))
      }
    } catch (e) {
      if (round === scanRound) {stopScan();hint.textContent = '扫码未启动，请允许相机权限，或使用手动配对。'}
    }
  }

  let peer, channel, active, counter = 0
  const paired = () => channel?.readyState === 'open'
  function updatePairing() {
    button.textContent = paired() ? 'WebRTC ✓' : 'WebRTC 配对'
    el('unpair').hidden = !peer
    el('dismiss').disabled = busy
    el('generate').disabled = !!peer || busy
    el('scan').hidden = !!peer || busy
    showDevices()
    input.disabled = !!peer
    el('copy').hidden = el('reply-label').hidden = !reply.value
  }
  function unpair(reason) {
    driveReady = null
    const old = peer, session = active
    active = peer = channel = null
    if (old) old.close()
    if (session) session.fail()
    reply.value = input.value = ''
    hint.textContent = reason
    if(dialog.open) dialog.scrollTop=0
    updatePairing()
  }
  const pair = () => { updatePairing(); if (!dialog.open) dialog.showModal() }
  button.onclick = pair
  el('dismiss').onclick = () => { if (!busy) dialog.close() }
  dialog.addEventListener('cancel',e=>{if(busy)e.preventDefault()})
  el('unpair').onclick = () => unpair('已断开。移除绑定可在电脑列表中操作。')
  el('generate').onclick = () => { if(!busy){clearGuide();stopScan();answerOffer(false)} }
  async function answerOffer(auto,ip) {
    if (peer) return
    let pc
    try {
      const offer = remoteCode(input.value,'offer')
      pc = peer = makePeer()
      updatePairing()
      hint.textContent = auto ? '2/3 正在生成连接回复…' : '正在生成回复…'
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
        ch.onclose = ch.onerror = () => { if (pc === peer) unpair('已断开，请从电脑列表重连。') }
        ch.onmessage = e => {
          if (pc !== peer) return
          if (e.data === 'WHEEL_PAUSED' || e.data === 'WHEEL_RUNNING') {
            driveReady = e.data === 'WHEEL_RUNNING'
            hint.textContent = driveReady ? '已配对 · 电脑已启动，请在驾驶页点连接。' : '已配对 · 请在电脑主窗口点「开始」，再进入驾驶页连接。'
            if (!driveReady && active) { game.disconnect(); report('电脑尚未开始驾驶，请点击电脑端「开始」') }
            return
          }
          const s = active
          if (pc === peer && s && typeof e.data === 'string' && e.data.startsWith(s.prefix)) s.receive(e.data.slice(s.prefix.length))
        }
      }
      // Keep the announced candidates and add a numeric route for LANs blocking mDNS.
      if (auto && privateIP(ip)) {
        offer.sdp = offer.sdp.replace(/^a=candidate:\S+ 1 udp \d+ [\w.-]+\.local\.? \d+ typ host[^\r\n]*/gim, line => {
          const fields = line.split(' ')
          fields[4] = ip
          return line + '\r\n' + fields.join(' ')
        })
      }
      await pc.setRemoteDescription(offer)
      const code = await localCode(pc, await pc.createAnswer())
      if (pc !== peer) return
      if (auto) return code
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
    if (driveReady === false) throw Error('PC paused')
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
    pair, paired, openRTC, ensurePC,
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
