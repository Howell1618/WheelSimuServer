Imports System
Imports System.IO
Imports System.Threading
Imports System.Windows.Forms
Imports System.Diagnostics
Imports Microsoft.Web.WebView2.Core
Imports Microsoft.Web.WebView2.WinForms

Partial Public Class frmSrv
    Private lan As LanPairing
    Private Sub PairCommand(msg As String)
        Dim core = rtcBrowser.CoreWebView2
        Try
            If msg = "lan:init" Then
                Dim choices As New System.Collections.Generic.List(Of String)
                For Each addr In System.Net.Dns.GetHostAddresses(System.Net.Dns.GetHostName())
                    If LanPairing.PrivateV4(addr) Then choices.Add(addr.ToString())
                Next
                core.PostWebMessageAsString("lan:ips:" & String.Join(",", choices))
            ElseIf msg.StartsWith("lan:ip:") Then
                Dim addr = System.Net.IPAddress.Parse(msg.Substring(7))
                If lan IsNot Nothing Then lan.Dispose()
                lan = Nothing
                Dim instance As LanPairing = Nothing
                instance = New LanPairing(addr, Sub(value)
                                                    PostUi(Sub()
                                                               If lan Is instance AndAlso rtcBrowser IsNot Nothing Then core.PostWebMessageAsString("lan:answer:" & value)
                                                           End Sub)
                                                End Sub)
                lan = instance
                core.PostWebMessageAsString("lan:cert:" & lan.CertificateInfo())
            ElseIf lan IsNot Nothing Then
                If msg.StartsWith("lan:offer:") Then
                    lan.Publish(msg.Substring(10))
                ElseIf msg = "lan:show" Then
                    core.PostWebMessageAsString("lan:qr:" & lan.PairCode())
                ElseIf msg = "lan:rotate" Then
                    lan.Rotate()
                    core.PostWebMessageAsString("lan:rotated")
                ElseIf msg = "lan:export" Then
                    Using picker As New SaveFileDialog With {.FileName = "WheelSimu-" & lan.Address & ".cer", .Filter = "Certificate (*.cer)|*.cer"}
                        If picker.ShowDialog(rtcWindow) = DialogResult.OK Then lan.ExportCertificate(picker.FileName)
                    End Using
                End If
            End If
        Catch ex As Exception
            core.PostWebMessageAsString("lan:error:" & ex.Message)
        End Try
    End Sub

    Private rtcWindow As Form
    Private rtcBrowser As WebView2
    Private rtcWatch As System.Threading.Timer
    Private ReadOnly rtcLock As New Object()
    Private rtcSession As Long
    Private rtcSerial As Long
    Private rtcLast As Long
    Private rtcEnded As Boolean

    Private Async Sub OpenRtc()
        If rtcWindow IsNot Nothing Then
            rtcWindow.Activate()
            Return
        End If
        If IsRunning() OrElse (mT_Listener IsNot Nothing AndAlso mT_Listener.IsAlive) Then
            MessageBox.Show("请先停止当前服务。Stop the current server first.")
            Return
        End If
        If Not driverReady Then
            Main_ShowinListBox(sStrings(gStringInt, 9), ListBox1)
            Return
        End If
        Dim dlg As New Form With {.Text = "WheelSimu · WebRTC", .ClientSize = New Drawing.Size(570, 660), .StartPosition = FormStartPosition.CenterParent}
        Try
            InitSingleX = CDbl(vJoyAxisMax) / WheelMaxAngle
            SingleX = InitSingleX
            ShakeRange = 0
            ResetPreviewControls()
            rtcWindow = dlg
            Dim view As New WebView2 With {.Dock = DockStyle.Fill}
            rtcBrowser = view
            dlg.Controls.Add(view)
            AddHandler dlg.FormClosed, Sub()
                                           If rtcWindow Is dlg Then StopServer()
                                       End Sub
            tacLinkMethod.Enabled = False
            Volatile.Write(serverRunning, True)
            btnStartSrv.Text = sStrings(gStringInt, 32)
            lblCntState.Text = "WebRTC"
            dlg.Show(Me)
            Dim folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WheelSimu", "WebRTC")
            Dim env = Await CoreWebView2Environment.CreateAsync(Nothing, folder)
            If rtcWindow IsNot dlg Then Return
            Await view.EnsureCoreWebView2Async(env)
            If rtcWindow IsNot dlg Then Return
            Dim core = view.CoreWebView2
            core.Settings.AreDevToolsEnabled = False
            core.Settings.AreDefaultContextMenusEnabled = False
            core.Settings.AreBrowserAcceleratorKeysEnabled = False
            AddHandler core.NavigationStarting, Sub(o, args) args.Cancel = args.Uri <> "about:blank"
            AddHandler core.NewWindowRequested, Sub(o, args) args.Handled = True
            AddHandler core.ProcessFailed, Sub(o, args)
                                               If rtcWindow Is dlg Then StopServer()
                                           End Sub
            AddHandler core.WebMessageReceived, Sub(o, args)
                                                    If rtcWindow IsNot dlg Then Return
                                                    Try
                                                        HandleRtc(args.TryGetWebMessageAsString())
                                                    Catch ex As Exception
                                                        StopServer()
                                                        ShowErr(ex)
                                                    End Try
                                                End Sub
            rtcWatch = New System.Threading.Timer(AddressOf CheckRtc, Nothing, 50, 50)
            Using reader As New StreamReader(GetType(frmSrv).Assembly.GetManifestResourceStream("WheelSimu.Rtc.html")), qrSource As New StreamReader(GetType(frmSrv).Assembly.GetManifestResourceStream("WheelSimu.QR.js"))
                core.NavigateToString(reader.ReadToEnd().Replace("/* QR_LIBRARY */", qrSource.ReadToEnd()))
            End Using
        Catch ex As Exception
            If rtcWindow Is dlg Then StopServer()
            If Not dlg.IsDisposed Then dlg.Dispose()
            If Not IsDisposed Then MessageBox.Show("WebRTC requires Microsoft Edge WebView2 Runtime. " & ex.Message)
        End Try
    End Sub

    Private Sub CloseRtc()
        Dim win = rtcWindow
        If win Is Nothing Then Return
        If lan IsNot Nothing Then lan.Dispose()
        lan = Nothing
        rtcWindow = Nothing
        rtcBrowser = Nothing
        If rtcWatch IsNot Nothing Then rtcWatch.Dispose()
        rtcWatch = Nothing
        SyncLock rtcLock
            rtcLast = 0
            rtcSession = 0
            rtcSerial = 0
            rtcEnded = True
        End SyncLock
        If Not win.IsDisposed AndAlso win.Visible Then win.Close()
        btnStartSrv.Text = sStrings(gStringInt, 26)
        lblCntState.Text = sStrings(gStringInt, 17)
    End Sub

    Private Sub CheckRtc(state As Object)
        SyncLock rtcLock
            If rtcLast = 0 OrElse Not IsRunning() OrElse AgeMs(rtcLast) < TimeoutMs Then Return
            rtcLast = 0
            rtcEnded = True
            ResetPreviewControls()
        End SyncLock
        PostUi(Sub()
                   If rtcBrowser IsNot Nothing AndAlso rtcEnded Then
                       lblCntState.Text = "WebRTC"
                       rtcBrowser.CoreWebView2.PostWebMessageAsString("neutral")
                   End If
               End Sub)
    End Sub

    Private Sub HandleRtc(msg As String)
        If msg IsNot Nothing AndAlso msg.StartsWith("lan:", StringComparison.Ordinal) Then
            PairCommand(msg)
            Return
        End If
        SyncLock rtcLock
            If Not IsRunning() OrElse rtcBrowser Is Nothing Then Return
            Dim core = rtcBrowser.CoreWebView2
            If msg = "reset" OrElse msg = "lost" Then
                rtcSession = 0
                rtcSerial = 0
                rtcLast = 0
                rtcEnded = True
                ResetPreviewControls()
                lblCntState.Text = "WebRTC"
                Return
            End If
            If msg Is Nothing OrElse msg.Length > MaxFrame + 32 OrElse Not msg.StartsWith("frame:", StringComparison.Ordinal) Then Return
            Dim parts = msg.Substring(6).Split(New Char() {":"c}, 3)
            Dim sid, serial As Long
            If parts.Length <> 3 OrElse Not Long.TryParse(parts(0), sid) OrElse Not Long.TryParse(parts(1), serial) OrElse sid < 1 OrElse sid < rtcSession Then Return
            If sid > rtcSession Then
                ResetPreviewControls()
                lastSequence = -1
                rtcSession = sid
                rtcSerial = 0
                rtcLast = 0
                rtcEnded = False
            End If
            If rtcEnded OrElse serial <= rtcSerial Then Return
            rtcSerial = serial
            If parts(2) = "STOP" Then
                rtcEnded = True
                rtcLast = 0
                ResetPreviewControls()
                lblCntState.Text = "WebRTC"
                core.PostWebMessageAsString("neutral")
                Return
            End If
            If Not parts(2).EndsWith("@", StringComparison.Ordinal) Then Return
            Dim code As Integer
            If Not ApplyFrame(parts(2).Substring(0, parts(2).Length - 1), False, code) Then Return
            If rtcLast = 0 Then core.PostWebMessageAsString("active")
            rtcLast = Stopwatch.GetTimestamp()
            StatusConnectedOnce()
            If FeedbackDue() Then core.PostWebMessageAsString(parts(0) & ":" & System.Text.Encoding.ASCII.GetString(AckBytes(code)))
        End SyncLock
    End Sub
End Class
