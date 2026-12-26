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
                core.PostWebMessageAsString(If(IsRunning(), "lan:run", "lan:pause"))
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
                        If picker.ShowDialog(Me) = DialogResult.OK Then lan.ExportCertificate(picker.FileName)
                    End Using
                End If
            End If
        Catch ex As Exception
            core.PostWebMessageAsString("lan:error:" & ex.Message)
        End Try
    End Sub

    Private rtcWindow As Panel
    Private rtcToggle As Button
    Private compactWidth As Integer

    Private pairingExpanded As Boolean
    Private Sub DisplayPairing(expand As Boolean)
        If rtcWindow Is Nothing Then Return
        SuspendLayout()
        Try
            If expand AndAlso rtcBrowser IsNot Nothing AndAlso rtcBrowser.CoreWebView2 IsNot Nothing Then rtcBrowser.CoreWebView2.PostWebMessageAsString("lan:display")
            If Not expand AndAlso rtcBrowser IsNot Nothing AndAlso rtcBrowser.CoreWebView2 IsNot Nothing Then
                rtcBrowser.CoreWebView2.PostWebMessageAsString("lan:hide")
            End If
            ' Keep WebView2 running outside the compact client area.
            pairingExpanded = expand
            rtcWindow.TabStop = expand
            If rtcBrowser IsNot Nothing Then rtcBrowser.TabStop = expand
            ClientSize = New Drawing.Size(compactWidth * If(expand, 2, 1), ClientSize.Height)
            If expand Then
                Dim area = Screen.FromControl(Me).WorkingArea
                If Right > area.Right Then Left = Math.Max(area.Left, area.Right - Width)
            End If
            rtcToggle.Text = If(expand, "收起配对面板  ›", "打开配对面板  ›")
        Finally
            ResumeLayout(True)
        End Try
    End Sub
    Private rtcBrowser As WebView2
    Private rtcWatch As System.Threading.Timer
    Private ReadOnly rtcLock As New Object()
    Private rtcSession As Long
    Private rtcSerial As Long
    Private rtcLast As Long
    Private rtcEnded As Boolean

    Private Sub SelectPairing(sender As Object, e As EventArgs) Handles optWebRTC.Click
        If optWebRTC.Checked Then OpenRtc()
    End Sub

    Private Sub StartDriving()
        lastOutputTitle = 0
        InitSingleX = CDbl(vJoyAxisMax) / WheelMaxAngle
        SingleX = InitSingleX
        ShakeRange = 0
        ResetPreviewControls()
        tacLinkMethod.Enabled = False
        ShowOutput("WebRTC - waiting for input")
        lastOutputTitle = 0
        Volatile.Write(serverRunning, True)
        btnStartSrv.Text = sStrings(gStringInt, 32)
        lblCntState.Text = "WebRTC"
        If rtcBrowser.CoreWebView2 IsNot Nothing Then rtcBrowser.CoreWebView2.PostWebMessageAsString("lan:run")
    End Sub

    Private Sub PauseDriving()
        Volatile.Write(serverRunning, False)
        SyncLock rtcLock
            rtcEnded = True
            rtcLast = 0
            ResetPreviewControls()
        End SyncLock
        tacLinkMethod.Enabled = True
        btnStartSrv.Text = sStrings(gStringInt, 26)
        lblCntState.Text = "WebRTC"
        If rtcBrowser.CoreWebView2 IsNot Nothing Then rtcBrowser.CoreWebView2.PostWebMessageAsString("lan:pause")
    End Sub

    Private Async Sub OpenRtc()
        If rtcWindow IsNot Nothing Then
            Return
        End If
        If IsRunning() OrElse (mT_Listener IsNot Nothing AndAlso mT_Listener.IsAlive) Then
            MessageBox.Show("请先停止当前服务。Stop the current server first.")
            Return
        End If
        compactWidth = ClientSize.Width
        Dim dlg As New Panel With {.Name = "pairPanel", .Left = compactWidth, .Top = 0, .Width = compactWidth, .Height = ClientSize.Height, .BackColor = Drawing.SystemColors.Control}
        Dim notice As New Label With {.Dock = DockStyle.Fill, .TextAlign = Drawing.ContentAlignment.MiddleCenter, .Text = "正在启动 WebRTC 配对…", .Padding = New Padding(18), .BackColor = Drawing.Color.FromArgb(16, 29, 42), .ForeColor = Drawing.Color.White}
        Dim startup As New System.Windows.Forms.Timer With {.Interval = 15000}
        Dim ready As Boolean = False
        Dim report As Action(Of String) =
            Sub(detail)
                If rtcWindow IsNot dlg OrElse dlg.IsDisposed Then Return
                startup.Stop()
                notice.Text = "WebRTC 配对界面未能启动" & vbCrLf & detail & vbCrLf & vbCrLf & "请切换到 UDP 再重新点 WebRTC。如果仍失败，请检查 Microsoft Edge WebView2 Runtime。"
                notice.Visible = True
                notice.BringToFront()
                lblCntState.Text = "WebRTC !"
            End Sub
        AddHandler startup.Tick, Sub() report("加载超时 · " & notice.Text)
        AddHandler dlg.Disposed, Sub() startup.Dispose()
        Try
            rtcWindow = dlg
            Dim view As New WebView2 With {.Dock = DockStyle.Fill}
            rtcBrowser = view
            dlg.Controls.Add(view)
            dlg.Controls.Add(notice)
            notice.BringToFront()
            Controls.Add(dlg)
            rtcToggle = New Button With {.Name = "togglePairing", .Location = PointToClient(lblNetMode.PointToScreen(Drawing.Point.Empty)), .Size = lblNetMode.Size}
            AddHandler rtcToggle.Click, Sub() DisplayPairing(Not pairingExpanded)
            Controls.Add(rtcToggle)
            rtcToggle.BringToFront()
            lblCntState.Text = "WebRTC"
            DisplayPairing(False)
            startup.Start()
            Dim folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WheelSimu", "WebRTC")
            Dim env = Await CoreWebView2Environment.CreateAsync(Nothing, folder)
            If rtcWindow IsNot dlg Then Return
            notice.Text = "正在初始化 WebView2…"
            Await view.EnsureCoreWebView2Async(env)
            If rtcWindow IsNot dlg Then Return
            Dim core = view.CoreWebView2
            core.Settings.AreDevToolsEnabled = False
            core.Settings.AreDefaultContextMenusEnabled = False
            core.Settings.AreBrowserAcceleratorKeysEnabled = False
            Const page As String = "https://pair.wheelsimu.invalid/index.html"
            Dim html As Byte()
            Using reader As New StreamReader(GetType(frmSrv).Assembly.GetManifestResourceStream("WheelSimu.Rtc.html")), qrSource As New StreamReader(GetType(frmSrv).Assembly.GetManifestResourceStream("WheelSimu.QR.js"))
                html = System.Text.Encoding.UTF8.GetBytes(reader.ReadToEnd().Replace("/* QR_LIBRARY */", qrSource.ReadToEnd()))
            End Using
            core.AddWebResourceRequestedFilter("https://pair.wheelsimu.invalid/*", CoreWebView2WebResourceContext.All)
            AddHandler core.WebResourceRequested,
                Sub(o, args)
                    If args.Request.Uri = page Then
                        args.Response = env.CreateWebResourceResponse(New MemoryStream(html, False), 200, "OK", "Content-Type: text/html; charset=utf-8" & vbCrLf & "Cache-Control: no-store")
                    Else
                        args.Response = env.CreateWebResourceResponse(Nothing, 404, "Not Found", "")
                    End If
                End Sub
            AddHandler core.NavigationStarting, Sub(o, args) args.Cancel = args.Uri <> page
            AddHandler core.NavigationCompleted,
                Sub(o, args)
                    If Not args.IsSuccess Then report("WebView2 · " & args.WebErrorStatus.ToString())
                End Sub
            AddHandler core.NewWindowRequested, Sub(o, args) args.Handled = True
            AddHandler core.ProcessFailed, Sub(o, args)
                                               If rtcWindow Is dlg Then StopServer()
                                           End Sub
            AddHandler core.WebMessageReceived, Sub(o, args)
                                                    If rtcWindow IsNot dlg OrElse args.Source <> page Then Return
                                                    Try
                                                        Dim msg = args.TryGetWebMessageAsString()
                                                        If msg = "lan:init" Then
                                                            ready = True
                                                            startup.Stop()
                                                            notice.Visible = False
                                                            lblCntState.Text = "WebRTC"
                                                        End If
                                                        If ready Then HandleRtc(msg)
                                                      If msg = "lan:init" AndAlso pairingExpanded Then core.PostWebMessageAsString("lan:display")
                                                    Catch ex As Exception
                                                        StopServer()
                                                        ShowErr(ex)
                                                    End Try
                                                End Sub
            rtcWatch = New System.Threading.Timer(AddressOf CheckRtc, Nothing, 50, 50)
            notice.Text = "正在加载本机配对页面…"
            core.Navigate(page)
        Catch ex As Exception
            If rtcWindow Is dlg AndAlso dlg.Parent IsNot Nothing Then
                report(ex.Message)
            ElseIf rtcWindow Is dlg Then
                StopServer()
                MessageBox.Show("WebRTC: " & ex.Message)
            ElseIf Not dlg.IsDisposed Then
                dlg.Dispose()
            End If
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
        If Not win.IsDisposed Then win.Dispose()
        If rtcToggle IsNot Nothing Then rtcToggle.Dispose()
        rtcToggle = Nothing
        If compactWidth > 0 Then ClientSize = New Drawing.Size(compactWidth, ClientSize.Height)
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
            If msg = "lan:collapse" Then
                DisplayPairing(False)
                Return
            End If
            PairCommand(msg)
            Return
        End If
        SyncLock rtcLock
            If rtcBrowser Is Nothing Then Return
            Dim core = rtcBrowser.CoreWebView2
            If msg = "reset" OrElse msg = "lost" Then
                rtcSession = 0
                rtcSerial = 0
                rtcLast = 0
                rtcEnded = True
                If IsRunning() Then ResetPreviewControls()
                lblCntState.Text = "WebRTC"
                Return
            End If
            If Not IsRunning() Then Return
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
