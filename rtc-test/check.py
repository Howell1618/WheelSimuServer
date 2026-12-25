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
 a.goto(url+'/receiver.html')
 m.goto(url+'/')
 print(errors,flush=True)
 a.wait_for_function('document.querySelector("#offer").value.length>0',timeout=7000)
 m.click('#rtc-button')
 m.fill('#pc-code',a.input_value('#offer'))
 m.click('#generate')
 m.wait_for_function('document.querySelector("#reply").value.length>0',timeout=8000)
 a.fill('#answer',m.input_value('#reply'))
 a.click('#accept')
 m.wait_for_timeout(1300)
 print(a.inner_text('#status'),m.inner_text('#rtc-hint'),errors,flush=True)
 m.wait_for_function('wheelSimu.api.paired()',timeout=6000)
 m.click('#dismiss')
 m.evaluate("wheelSimu.go('settings')")
 m.wait_for_timeout(100)
 m.evaluate("""()=>{let g=wheelSimu;g.go('drive');window.feed=setInterval(()=>{if(g.steering)g.steering.orientation({beta:10,gamma:-80},Date.now())},16)}""")
 m.wait_for_timeout(300)
 for i in range(2):
  m.evaluate('wheelSimu.connect()')
  m.wait_for_timeout(460)
  print(m.evaluate('[wheelSimu.connected,wheelSimu.status,wheelSimu.session?.ledger.ack]'),errors[:2],flush=True)
  assert m.evaluate('wheelSimu.connected')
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