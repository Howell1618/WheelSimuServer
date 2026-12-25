from playwright.sync_api import sync_playwright
from http.server import ThreadingHTTPServer,SimpleHTTPRequestHandler
from threading import Thread
class H(SimpleHTTPRequestHandler):
 def log_message(self,*a):pass
s=ThreadingHTTPServer(('127.0.0.1',0),H)
Thread(target=s.serve_forever,daemon=True).start()
url='http://127.0.0.1:'+str(s.server_port)
with sync_playwright() as p:
 b=p.chromium.launch(executable_path='/usr/bin/google-chrome',args=['--no-sandbox','--disable-background-timer-throttling'])
 a=b.new_page()
 m=b.new_page(viewport={'width':390,'height':844})
 errors=[]
 for page in [a,m]:page.on('pageerror',lambda e:errors.append(str(e)))
 a.add_init_script("""window.framesSeen=[];window.chrome.webview={addEventListener:(n,fn)=>window.ack=fn, postMessage:v=>{
 if(v.startsWith('frame:')){framesSeen.push(v);let cc=v.match(/CC=(\\d+)/);if(cc && !window.drop)ack({data:v.split(':')[1]+':OK:FF=0,CC='+cc[1]+'@'})}}}""")
 import hashlib,hmac,json
 secret='ab'*32
 m.add_init_script("""navigator.mediaDevices.getUserMedia=async()=>{
 let img=new Image();img.src=localStorage.fakeQR;await img.decode()
 const canvas=document.createElement('canvas');canvas.width=canvas.height=490
 canvas.getContext('2d').drawImage(img,0,0,490,490)
 window.cameraStream=canvas.captureStream(10); return cameraStream
 }""")
 offline=True
 def handle(route):
  if offline:route.abort();return
  req=route.request
  headers={'Access-Control-Allow-Origin':url,'Access-Control-Allow-Private-Network':'true','Access-Control-Allow-Methods':'POST, OPTIONS'}
  if req.method=='OPTIONS':route.fulfill(status=200,headers=headers);return
  msg,tag=req.post_data.rsplit('|',1)
  assert hmac.new(bytes.fromhex(secret),msg.encode(),hashlib.sha256).hexdigest()==tag
  if msg.startswith('get|'):result='b'*32+'|'+a.input_value('#offer')
  else:
   a.evaluate("value=>lanEvent('lan:answer:'+value)",msg.split('|')[2])
   result='ok'
  route.fulfill(status=200,body=result,headers=headers)
 m.route('https://192.168.1.40:5053/pair',handle)
 a.goto(url+'/receiver.html')
 m.goto(url+'/')
 a.locator('#copy:enabled').wait_for(state='attached',timeout=8000)
 import base64,subprocess,plistlib
 der=subprocess.check_output(['openssl','req','-new','-x509','-newkey','rsa:2048','-nodes','-keyout','/tmp/wkey','-outform','DER','-subj','/CN=WheelSimu 192.168.1.40 12345678'],stderr=subprocess.DEVNULL)
 qr=a.evaluate("""v=>{lanEvent('lan:qr:'+v);return document.querySelector('#qr').toDataURL()}""",'WHEEL2|192.168.1.40|'+secret+'|'+base64.b64encode(der).decode())
 m.evaluate("v=>localStorage.fakeQR=v",qr)
 m.click('#rtc-button')
 m.click('#scan')
 m.wait_for_timeout(1600)
 print('diagnostic',errors,m.inner_text('#rtc-hint'))
 m.locator('#devices button').first.wait_for(timeout=8000)
 assert m.locator('#rtc-dialog').is_visible() and '5053' in m.inner_text('#rtc-hint')
 assert '已保存' in m.inner_text('#rtc-saved')
 m.locator('#cert-code').wait_for(timeout=5000)
 assert m.inner_text('#cert-code')==hashlib.sha256(der).hexdigest()[:16].upper()
 assert not m.locator('#profile').is_visible()
 m.check('#verified')
 for item in ('profile','cer'):
  with m.expect_download(timeout=5000) as result: m.click('#'+item)
  content=result.value.path().read_bytes()
  if item=='cer':assert content==der
  else:
   payload=plistlib.loads(content)['PayloadContent']
   assert len(payload)==1 and payload[0]['PayloadContent']==der and payload[0]['PayloadType']=='com.apple.security.root' and secret.encode() not in content
 print('PASS certificate scan and matching downloads')
 print('PASS saved on HTTPS failure, dialog retained')
 m.reload(wait_until='networkidle')
 a.reload()
 a.locator('#copy:enabled').wait_for(state='attached',timeout=8000)
 m.evaluate("""()=>{let g=wheelSimu;g.go('drive');window.feed=setInterval(()=>{if(g.steering)g.steering.orientation({beta:10,gamma:-80},Date.now())},16)}""")
 m.wait_for_timeout(350)
 def check():
  assert not m.locator('#rtc-dialog').is_visible()
  assert not m.evaluate('wheelSimu.connected')
 m.evaluate('wheelSimu.connect()')
 check()
 assert '5053' in m.evaluate('wheelSimu.status[0]')
 print('PASS offline saved PC without scan')
 offline=False
 m.evaluate('wheelSimu.connect()')
 check()
 assert '开始' in m.evaluate('wheelSimu.status[0]')
 print('PASS paired but PC stopped without scan')
 a.evaluate("lanEvent('lan:run')")
 m.wait_for_timeout(400)
 m.evaluate('wheelSimu.connect()')
 m.wait_for_timeout(500)
 assert m.evaluate('wheelSimu.connected')
 m.evaluate('wheelSimu.disconnect()')
 m.reload(wait_until="networkidle")
 a.reload()
 a.locator('#copy:enabled').wait_for(state='attached',timeout=8000)
 a.evaluate("lanEvent('lan:run')")
 m.evaluate("wheelSimu.go('settings')")
 m.wait_for_timeout(100)
 m.evaluate("""()=>{let g=wheelSimu;g.go('drive');window.feed=setInterval(()=>{if(g.steering)g.steering.orientation({beta:10,gamma:-80},Date.now())},16)}""")
 m.wait_for_timeout(300)
 for i in range(2):
  m.evaluate('wheelSimu.connect()')
  m.wait_for_timeout(460)
  print(m.evaluate('[wheelSimu.connected,wheelSimu.status,wheelSimu.session?.ledger.ack]'),errors[:2],flush=True)
  assert m.evaluate('wheelSimu.connected')
  assert not m.locator('#rtc-dialog').is_visible()
  print('PASS driving page reconnect without scanning')
  if i==0:m.evaluate('wheelSimu.disconnect()')
  else:
   a.evaluate('window.drop=true')
   m.wait_for_timeout(1850)
   assert not m.evaluate('wheelSimu.connected')
  m.wait_for_timeout(100)
 print(a.evaluate('[framesSeen.length,framesSeen[0],framesSeen.filter(x=>x.endsWith("STOP")),data.ordered,data.maxRetransmits]'))
 print(errors[:3])
 assert not errors
 b.close()