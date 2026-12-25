using System;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using System.Threading.Tasks;
class Smoke:WheelSimuServer.frmSrv {
 protected override void OnLoad(EventArgs e) {Console.WriteLine("DOM onload");BeginInvoke((Action)Test);}
 object field(string n){return typeof(WheelSimuServer.frmSrv).GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(this);}
 async void Test(){
  try{
   Console.WriteLine("DOM clicking start");typeof(WheelSimuServer.frmSrv).GetField("driverReady",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(this,true);
   ((TabControl)Controls.Find("tacLinkMethod",true)[0]).SelectedIndex=1;
   int original=ClientSize.Width;
   ((RadioButton)Controls.Find("optWebRTC",true)[0]).PerformClick();
   if ((bool)field("serverRunning"))throw new Exception("unexpected driving");
   var view=(WebView2)field("rtcBrowser");
   view.NavigationStarting+=(o,e)=>Console.WriteLine("NAV "+e.Uri.Substring(0,Math.Min(38,e.Uri.Length))+" cancelled="+e.Cancel);
   view.NavigationCompleted+=(o,e)=>Console.WriteLine("RESULT "+e.IsSuccess+" "+e.WebErrorStatus);
   for(int i=0;i<50;i++){
    await Task.Delay(500);
    if(i%6==0) foreach(Control ctrl in view.Parent.Controls) if(ctrl is Label && ctrl.Visible)Console.WriteLine("DOM notice: "+ctrl.Text);
    if(view.CoreWebView2==null) continue;
    var v=await view.ExecuteScriptAsync("JSON.stringify([document.body.innerText.slice(0,110),document.querySelector('#offer')?.value.length])");
    if(i%6==0) Console.WriteLine("DOM "+v);
    if(v.Contains("5053") && await view.ExecuteScriptAsync("document.querySelector('#offer').value.length>30")=="true"){
     Console.WriteLine("DOM QR before start");
     await Task.Delay(800);
     if(await view.ExecuteScriptAsync("!document.querySelector('#qr').hidden && document.querySelector('#qr').width>100")!="true") throw new Exception("no QR");
     foreach(Control ctrl in view.Parent.Controls)if(ctrl is Label && ctrl.Visible)throw new Exception("Page hidden by notice");
     if(ClientSize.Width!=2*original || view.Parent.Width!=original || view.Parent.Height!=ClientSize.Height) throw new Exception("panel size");
     var lan=field("lan");
     ((Button)Controls.Find("btnStartSrv",true)[0]).PerformClick();
     if(!(bool)field("serverRunning"))throw new Exception("start");
     await view.ExecuteScriptAsync("document.getElementById('collapse').click()");
     await Task.Delay(400);
     if(ClientSize.Width!=original || view.Visible || field("lan")!=lan || !(bool)field("serverRunning"))throw new Exception("panel collapse");
     ((Button)Controls.Find("togglePairing",true)[0]).PerformClick();
     await Task.Delay(300);
     if(ClientSize.Width!=2*original || field("lan")!=lan || !view.Visible)throw new Exception("panel restore");
     Console.WriteLine("PASS visible="+view.Visible+" QR + ICE offer + LAN listener");
     ((Button)Controls.Find("btnStartSrv",true)[0]).PerformClick();
     if(ClientSize.Width!=2*original || (bool)field("serverRunning") || field("lan")!=lan)throw new Exception("stop");
     ((RadioButton)Controls.Find("optUDP",true)[0]).PerformClick();
     if(ClientSize.Width!=original || field("lan")!=null)throw new Exception("switch");
     Console.WriteLine("PASS panel independent of Start and Stop");
     Console.WriteLine("PASS panel hide/reopen, service stays up until Stop"); Environment.Exit(0);
    }
   }
   throw new Exception("window did not load");
  }catch(Exception ex){Console.WriteLine(ex);Environment.Exit(2);}
 }
 [STAThread] static void Main(){var watchdog = new System.Threading.Thread(delegate(){System.Threading.Thread.Sleep(45000);Console.WriteLine("DOM timeout"); Environment.Exit(4);});watchdog.IsBackground=true;watchdog.Start();
Application.ThreadException+=(o,t)=>{Console.WriteLine(t.Exception);Environment.Exit(5);};Console.WriteLine("DOM main"); Application.EnableVisualStyles(); var f=new Smoke();  Application.Run(f);}
}