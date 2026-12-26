Imports System.Reflection, System.Threading, System.ComponentModel, System.Runtime.InteropServices
Imports System
Imports System.Net
Imports System.Net.Sockets
Imports System.Text
Imports System.Globalization
Imports System.Diagnostics
Imports System.Collections.Generic
Imports vJoyInterfaceWrap.vJoy
Imports InTheHand.Net.Bluetooth
Imports InTheHand.Net.Sockets

Public Class frmSrv

    ' WheelSimu 7 preview: LAN discovery, opt-in by starting a Wi-Fi server.
    Private previewDiscovery As UdpClient
    Private previewDiscoveryLock As New Object()

    Private Sub StartPreviewDiscovery(ByVal controlPort As Integer, ByVal protocol As String)
        SyncLock previewDiscoveryLock
            StopPreviewDiscovery()
            Dim listener As UdpClient = Nothing
            Try
                Dim advertised As IPAddress = IPAddress.Parse(IPData(1).IP)
                listener = New UdpClient(AddressFamily.InterNetwork)
                listener.ExclusiveAddressUse = True
                listener.Client.Bind(New IPEndPoint(IPAddress.Any, 5052))
                previewDiscovery = listener
                Dim activeListener As UdpClient = listener
                PostUi(Sub() Main_ShowinListBox("Discovery listening: UDP 5052; control " & advertised.ToString() & ":" & controlPort.ToString() & " " & protocol, ListBox1))
                Dim worker As New Thread(Sub()
                    Try
                        While True
                            Dim remote As New IPEndPoint(IPAddress.Any, 0)
                            Dim request = Encoding.UTF8.GetString(activeListener.Receive(remote))
                            If request.Trim(ChrW(0)).Trim() <> "WHEELSIMU_DISCOVER_V1" Then Continue While
                            Try
                                Dim name = Environment.MachineName.Replace("|", "_")
                                Dim response = Encoding.UTF8.GetBytes("WHEELSIMU_V1|" & name & "|" & controlPort & "|" & protocol)
                                ' Reply from the advertised control interface. When the listener's
                                ' route selects that interface, use the discovery socket itself.
                                Dim routeAddress As IPAddress
                                Using route As New Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)
                                    route.Connect(remote)
                                    routeAddress = DirectCast(route.LocalEndPoint, IPEndPoint).Address
                                End Using
                                If advertised.Equals(IPAddress.Any) OrElse routeAddress.Equals(advertised) Then
                                    activeListener.Send(response, response.Length, remote)
                                Else
                                    Using responseSocket As New UdpClient(New IPEndPoint(advertised, 0))
                                        responseSocket.Send(response, response.Length, remote)
                                    End Using
                                End If
                                Dim peerText As String = remote.ToString()
                                PostUi(Sub() Main_ShowinListBox("Discovery reply sent to " & peerText, ListBox1))
                            Catch ex As SocketException
                                Dim detail As String = ex.Message
                                PostUi(Sub() Main_ShowinListBox("Discovery reply failed: " & detail, ListBox1))
                            End Try
                        End While
                    Catch ex As ObjectDisposedException
                    Catch ex As SocketException
                        SyncLock previewDiscoveryLock
                            If Object.ReferenceEquals(previewDiscovery, activeListener) Then
                                Dim detail As String = ex.Message
                                PostUi(Sub() Main_ShowinListBox("Discovery listener stopped: " & detail, ListBox1))
                                previewDiscovery = Nothing
                                activeListener.Close()
                            End If
                        End SyncLock
                    End Try
                End Sub)
                worker.IsBackground = True
                worker.Start()
            Catch ex As Exception
                If listener IsNot Nothing Then listener.Close()
                previewDiscovery = Nothing
                Dim detail As String = ex.Message
                PostUi(Sub() Main_ShowinListBox("Discovery start failed (UDP 5052): " & detail, ListBox1))
            End Try
        End SyncLock
    End Sub

    Private Sub StopPreviewDiscovery()
        SyncLock previewDiscoveryLock
            If previewDiscovery IsNot Nothing Then
                previewDiscovery.Close()
                previewDiscovery = Nothing
            End If
        End SyncLock
    End Sub

    Private Sub ResetPreviewControls()
        lastOutputTick = 0
        sCheckCode = 0
        connectedShown = False
        compactFeedback = False
        feedbackHz = 0
        lastFeedbackTick = 0
        Angle = 0
        XTotalMove = 0
        Throttle = 0
        Brake = 0
        Clutch = 0
        HandBrake = 0
        tmpThrottle = 0
        tmpBrake = 0
        tmpClutch = 0
        tmpHandBrake = 0
        sGearUp = 0
        sGearDn = 0
        sTBType = 2
        Interlocked.Exchange(mFFBData, 0)
        Try
            If ReportId > 0 Then js_update("UPDATE")
        Catch ex As Exception
        End Try
    End Sub

    Dim mS_Listener As Socket
    Dim mT_Listener As Thread
    'Dim mT_Shower As Thread
    Dim ss As Socket
    Private serverRunning As Boolean = False
    Private driverReady As Boolean = False
    Private lastSequence As Integer = -1
    Private lastUiTick As Long = 0
    Private uiPending As Integer = 0
    Private feedbackBlock As Integer = 0
    Private Const TimeoutMs As Integer = 1500
    Private Const MaxFrame As Integer = 512
    Dim mFlag_TCP As Boolean = False
    Dim mUdpRemoteHost As String
    Dim mUdpRemotePort As Integer = 5050
    Dim mUdpRemotePoint As IPEndPoint
    Dim mUdpConnected As Boolean = False
    Dim mConnectMode As Integer = 0 '0 bluetooth  1 wifi

    Structure IPFormat
        Dim IP As String
        Dim Port As Integer
        Dim PotentialIP() As String

        Sub New(ByVal i As Integer)
            ReDim PotentialIP(i)
        End Sub
    End Structure

    Dim IPData(1) As IPFormat
    'Dim IPData1 As IPFormat = New IPFormat(0)


    Dim TryTimes As Integer = 1

    Dim MaxX As Integer
    Dim MaxY As Integer
    Dim MidX As Integer
    Dim MidY As Integer
    Dim SingleX As Double
    Dim InitSingleX As Double = 1

    Dim Throttle As Integer
    Dim Brake As Integer
    Dim Clutch As Integer
    Dim HandBrake As Integer

    Dim tmpBrake, tmpThrottle, tmpClutch, tmpHandBrake As Integer
    Dim Angle As Double
    Dim TmpAngle As Double    'DEBUG  还未输出的转向角
    Dim ShakeRange As Double  'vJoy模式中转向角防抖参数
    'Dim sSet As Integer
    Dim sGear As Integer
    Dim sGearUp As Integer
    Dim sGearDn As Integer
    'Dim sSetSR As Integer
    Dim sTBType As Integer
    Dim TmpSetSR As Integer
    Dim sTBSkip As Integer
    Dim TmpGear As Integer
    Dim TmpSet As Integer
    Dim TimsUp As Integer = 0
    Dim TimsDn As Integer = 0
    Dim LastThrottle, LastBrake As Integer
    Dim sCheckCode As Integer
    Dim DRatio As Double = 1

    '------- 方向盘模拟类型 -------
    '0 --- GTA5
    '1 --- 神力科莎 键盘鼠标
    '2 --- 神力科莎 vJoy
    Dim WheelType As Integer = 2


    Dim LastAngle As Double
    Dim XTotalMove As Double   'vJoy模式中为稳定转向角

    Dim TAmax, TAmin As Double  'DEBUG 最大/最小转向角
    Dim Kup As Integer
    Dim Kdn As Integer
    Delegate Sub wt_chaozuoLBox(ByVal TmpStr As String, ByRef LBox As Object)
    Delegate Sub wt_chaozuoTBox(ByVal TmpStr As String, ByRef TBox As Object)
    Delegate Sub wt_chaozuoKey(ByVal TmpStr As String, ByVal Act As Integer)


    Dim vJoy As New vJoyInterfaceWrap.vJoy
    Dim vJoyDeviceList As New ListBox
    Dim ReportId As Integer
    Dim WheelMaxAngle As Integer = 900
    Dim vJoyAxisMax As Integer = 32768

    Dim mFlag_Close As Boolean = False

    Dim mFlag_FFB As Boolean = True
    Dim mFFBData As Integer = 0

    Dim Language As String
    Public gStringInt As Integer


    ''' <summary>
    ''' 返回某进程PID
    ''' </summary>
    ''' <param name="ProcessName">进程名(不带后缀)</param>
    ''' <returns></returns>
    ''' <remarks></remarks>
    Public Function ProcessPidOnly(ByVal ProcessName As String) As String
        Dim myProcess As Process() = Process.GetProcessesByName(ProcessName)
        Dim pid As String = ""
        If myProcess.Length - 1 = 0 Then
            pid = myProcess(0).Id
        Else
            For i As Short = 0 To myProcess.Length - 1
                pid = pid & myProcess(i).Id & ";"
            Next
        End If
        Return pid
    End Function


    Private Sub frmSrv_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load
        Me.Text = "WheelSimu Server " & My.Application.Info.Version.ToString() & " x64"
        outputLine.Visible = False
        outputLine.AutoEllipsis = True
        outputLine.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        outputLine.Height = ListBox1.ItemHeight * 2
        Controls.Add(outputLine)
        Dim PIDList() As String
        Dim MyPID As String

        Try
            Dim strHostName As String = System.Net.Dns.GetHostName()

            lblVersionNo.Text = "Ver " & My.Application.Info.Version.ToString

            InitString()

            Language = My.Computer.Info.InstalledUICulture.EnglishName
            If Language.Contains("Chinese") Then
                gStringInt = 1
            Else
                gStringInt = 0
            End If
            ' Do not kill another process; vJoy acquisition reports ownership conflicts.

            btnStartSrv.Text = sStrings(gStringInt, 26)
            btn_FFB.Text = IIf(mFlag_FFB = True, sStrings(gStringInt, 24), sStrings(gStringInt, 25))
            btnIP.Text = sStrings(gStringInt, 27)
            btnTest.Text = sStrings(gStringInt, 21) & IIf(mFlag_DataChange = True, sStrings(gStringInt, 22), sStrings(gStringInt, 23))
            lblCntState.Text = sStrings(gStringInt, 29)
            gboxNetwork.Text = sStrings(gStringInt, 35)
            gboxGame.Text = sStrings(gStringInt, 36)
            gboxData.Text = sStrings(gStringInt, 37)
            lblSwitchTestMode.Text = sStrings(gStringInt, 38)
            optUDP.Checked = True
            lblNetMode.Text = sStrings(gStringInt, 39)



            'WIFI方式初始化
            IPData(0) = New IPFormat(0)
            IPData(1) = New IPFormat(0)


            Dim addresses As New List(Of String)
            For Each ip As IPAddress In Dns.GetHostAddresses(strHostName)
                If ip.AddressFamily = AddressFamily.InterNetwork AndAlso Not IPAddress.IsLoopback(ip) Then addresses.Add(ip.ToString())
            Next
            IPData(1).IP = If(addresses.Count > 0, addresses(0), "0.0.0.0")
            IPData(1).PotentialIP = addresses.ToArray()
            tboxIP.Text = IPData(1).IP
            For Each ip As String In addresses
                Main_ShowinListBox(sStrings(gStringInt, 2) & ip, ListBox1)
            Next

            '^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^



            '---------------------- 开始初始化vJoy设备 ----------------------

            If Not vJoy.vJoyEnabled Then
                Err.Raise(1, "vJoy", sStrings(gStringInt, 6))
            End If

            If Not GetExistingDevices() Then
                Err.Raise(2, "vJoy", sStrings(gStringInt, 7))
            End If

            If Not vJoy.AcquireVJD(GetCurrentReportId()) Then
                Err.Raise(3, "vJoy", sStrings(gStringInt, 8))
            End If

            If Not js_update("INIT") Then
                Err.Raise(4, "vJoy", sStrings(gStringInt, 9))
            End If

            vJoy.FfbRegisterGenCB(New vJoyInterfaceWrap.vJoy.FfbCbFunc(AddressOf FfbFunction1), CType(Nothing, Object))
            driverReady = True
            Main_ShowinListBox("vJoy #" & ReportId.ToString() & If(gStringInt = 1, " 初始化成功", " initialized"), ListBox1)

            Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 10), ListBox1)
            'vvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvv

            '--------bluetooth
            If InitBluetooth() = True AndAlso mConnectMode = 0 Then
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 43), ListBox1)
            Else
                tacLinkMethod.SelectedTab = TabPage2
                mConnectMode = 1
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 47), ListBox1)
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 44), ListBox1)
            End If

            Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 5), ListBox1)

        Catch ex As Exception
            ShowErr(ex)
        End Try

    End Sub


    Private Function InitBluetooth() As Boolean
        Try
            Dim btinfo As BluetoothRadio = BluetoothRadio.Default
            If btinfo Is Nothing Then Throw New InvalidOperationException("No Bluetooth radio detected.")
            Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 46) & btinfo.Name, ListBox1)
            InitBluetooth = True
        Catch ex As Exception
            InitBluetooth = False
            ShowErr(ex)
            PostUi(Sub() Main_ShowinListBox(ex.ToString(), ListBox1))
        End Try
    End Function

    Private Sub PostUi(ByVal action As System.Action)
        If IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Return
        Try
            If InvokeRequired Then
                BeginInvoke(action)
            Else
                action()
            End If
        Catch ex As InvalidOperationException
        End Try
    End Sub

    Private Sub ShowErr(ByRef ex)
        Dim message As String = CStr(ex.Message)
        PostUi(Sub() Main_ShowinListBox(message, ListBox1))
    End Sub

    '^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^
    '----------------------------- vJoy Function -----------------------------
    Private Function GetExistingDevices() As Boolean
        'Populate the list of target devices with the Report IDs Of all existing devices
        Dim exist As Boolean = False

        For i As Integer = 1 To 16
            If (vJoy.GetVJDStatus(i) = VjdStat.VJD_STAT_FREE) Then
                exist = True
                vJoyDeviceList.Items.Add(i)
            End If

        Next

        If (exist) Then
            vJoyDeviceList.SelectedIndex = 0
        End If

        Return exist
    End Function

    Private Function GetCurrentReportId() As Integer
        'Get the selected value from the target's listbox
        If (vJoyDeviceList.SelectedIndex < 0) Then
            Return -1
        End If

        Dim str As String = vJoyDeviceList.SelectedItem.ToString()
        If Not IsNothing(str) Then
            ReportId = Val(vJoyDeviceList.SelectedItem.ToString())
        End If

        Return ReportId
    End Function

    'Fill the data structure with data collected from the controls
    'Then send to vJoy Device
    Private ReadOnly outputLine As New System.Windows.Forms.Label()
    Private fullLogHeight As Integer
    Private lastOutputTick As Long
    Private lastDeviceRetry As Long

    Private Sub ShowOutput(ByVal detail As String)
        If Not Volatile.Read(mFlag_DataChange) OrElse IsDisposed OrElse Disposing Then Return
        If Me.InvokeRequired Then
            PostUi(Sub() ShowOutput(detail))
            Return
        End If
        outputLine.Text = detail
    End Sub

    Private Function js_update(ByVal Action As String) As Boolean
        Dim Report As vJoyInterfaceWrap.vJoy.JoystickState
        Dim ButtonCount As Integer = 2
        Dim TmpButton(ButtonCount) As Integer


        Try
            ' If no target selected then NO-OP
            If ReportId < 1 Then
                Err.Raise(5, "vJoy", sStrings(gStringInt, 7))
            End If

            ' Report Id
            Report.bDevice = CByte(ReportId)

            Select Case Action

                Case "UPDATE"
                    ' Axes
                    'Value in the range 0x1-0x8000
                    If sTBType = 1 Then
                        '非线性

                        tmpBrake = If(Brake > 0, Math.Min(vJoyAxisMax, tmpBrake + sTBSkip), 0)
                        tmpThrottle = If(Throttle > 0, Math.Min(vJoyAxisMax, tmpThrottle + sTBSkip), 0)
                        tmpHandBrake = If(HandBrake > 0, Math.Min(vJoyAxisMax, tmpHandBrake + sTBSkip), 0)
                        tmpClutch = If(Clutch > 0, Math.Min(vJoyAxisMax, tmpClutch + sTBSkip), 0)
                        If tmpBrake > vJoyAxisMax Then tmpBrake = vJoyAxisMax
                        If tmpThrottle > vJoyAxisMax Then tmpThrottle = vJoyAxisMax
                        If tmpHandBrake > vJoyAxisMax Then tmpHandBrake = vJoyAxisMax
                        If tmpClutch > vJoyAxisMax Then tmpClutch = vJoyAxisMax
                    ElseIf sTBType = 2 Then
                        tmpBrake = CInt(Brake * vJoyAxisMax / 100)
                        tmpThrottle = CInt(Throttle * vJoyAxisMax / 100)
                        tmpHandBrake = CInt(HandBrake * vJoyAxisMax / 100)
                        tmpClutch = CInt(Clutch * vJoyAxisMax / 100)
                    End If


                    '^^^^^^^^^^^^^^^^^^^^^^^^^^^^转向角防抖^^^^^^^^^^^^^^^^^^^^^^^^^^^^
                    If Math.Abs(Angle - XTotalMove) > ShakeRange Then
                        XTotalMove = Angle
                    End If
                    'vvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvv

                    Dim axis As Double = 16384.0 + XTotalMove * SingleX * Interlocked.CompareExchange(DRatio, 0.0, 0.0)
                    Report.AxisX = CInt(Math.Max(0.0, Math.Min(CDbl(vJoyAxisMax), axis)))

                    Report.AxisY = tmpThrottle
                    Report.AxisZ = tmpBrake
                    Report.AxisXRot = tmpHandBrake
                    Report.AxisYRot = tmpClutch


                    'Buttons   Button1按下 0001 - Button1弹起 0000
                    If (sGearUp = 1) Then TmpButton(0) = 1 Else TmpButton(0) = 0 '升档
                    If (sGearDn = 1) Then TmpButton(1) = 1 Else TmpButton(1) = 0 '降档

                Case "INIT"
                    ' Axes
                    Report.AxisX = vJoyAxisMax \ 2
                    Report.AxisY = 0
                    Report.AxisZ = 0
                    Report.AxisXRot = 0
                    Report.AxisYRot = 0
                    Report.AxisZRot = 0
                    Report.Slider = 0
                    Report.Dial = 0

                    'Not implemented
                    Report.AxisVBRX = 0
                    Report.AxisVBRY = 0
                    Report.AxisVBRZ = 0
                    Report.AxisVX = 0
                    Report.AxisVY = 0
                    Report.AxisVZ = 0
                    Report.Aileron = 0
                    Report.Rudder = 0
                    Report.Throttle = 0
                    Report.Wheel = 0


            End Select

            '计算发给vJoy的Button值

            Report.Buttons = 0
            For i As Integer = 0 To ButtonCount - 1
                Report.Buttons += TmpButton(i) * (2 ^ i)
            Next

            'Send info to selected vJoy Device
            Dim applied As Boolean = vJoy.UpdateVJD(ReportId, Report)
            If Not applied AndAlso Action = "UPDATE" AndAlso driverReady AndAlso (lastDeviceRetry = 0 OrElse AgeMs(lastDeviceRetry) >= 1000) Then
                lastDeviceRetry = Stopwatch.GetTimestamp()
                If vJoy.GetVJDStatus(CUInt(ReportId)) = VjdStat.VJD_STAT_FREE AndAlso vJoy.AcquireVJD(CUInt(ReportId)) Then
                    applied = vJoy.UpdateVJD(ReportId, Report)
                End If
            End If
            If Action = "UPDATE" AndAlso driverReady AndAlso Volatile.Read(mFlag_DataChange) AndAlso (lastOutputTick = 0 OrElse AgeMs(lastOutputTick) >= 150) Then
                lastOutputTick = Stopwatch.GetTimestamp()
                If applied Then
                    ShowOutput("X=" & Report.AxisX & " Y=" & Report.AxisY & " Z=" & Report.AxisZ & " Btn=" & Report.Buttons & " CC=" & sCheckCode)
                Else
                    ShowOutput("WRITE FAILED")
                End If
            End If
            js_update = applied


        Catch ex As Exception
            js_update = False
            ShowErr(ex)
        End Try

    End Function

    'vvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvv

    '服务端

    Private Function IsRunning() As Boolean
        Return Volatile.Read(serverRunning)
    End Function

    Private Function AgeMs(ByVal tick As Long) As Double
        Return (Stopwatch.GetTimestamp() - tick) * 1000.0 / Stopwatch.Frequency
    End Function

    Private Sub Status(ByVal state As Integer, Optional ByVal log As Integer = 0)
        PostUi(Sub()
                   If Not IsRunning() Then Return
                   lblCntState.Text = sStrings(gStringInt, state)
                   If log <> 0 Then Main_ShowinListBox(sStrings(gStringInt, log), ListBox1)
               End Sub)
    End Sub

    Private Sub CloseTransport()
        Try
            If ss IsNot Nothing Then ss.Close()
        Catch
        End Try
        Try
            If mS_Listener IsNot Nothing Then mS_Listener.Close()
        Catch
        End Try
        Try
            If mBluetoothClient IsNot Nothing Then mBluetoothClient.Dispose()
        Catch
        End Try
        Try
            If mBluetoothListener IsNot Nothing Then mBluetoothListener.Stop()
        Catch
        End Try
        StopPreviewDiscovery()
    End Sub

    Private Sub StopServer()
        Volatile.Write(serverRunning, False)
        tacLinkMethod.Enabled = True
        CloseRtc()
        CloseTransport()
        If mT_Listener IsNot Nothing AndAlso mT_Listener.IsAlive Then
            If Not mT_Listener.Join(2000) Then
                Main_ShowinListBox("Worker still stopping; restart blocked.", ListBox1)
                Return
            End If
        End If
        mT_Listener = Nothing
        ResetPreviewControls()
    End Sub

    Private Sub RunServer()
        Try
            If mConnectMode = 1 AndAlso Not mFlag_TCP Then
                RunUdp()
            Else
                While IsRunning()
                    Try
                        If mConnectMode = 0 Then
                            mBluetoothClient = mBluetoothListener.AcceptBluetoothClient()
                            If Not IsRunning() Then Exit While
                            RunBluetoothStream(mBluetoothClient)
                        Else
                            ss = mS_Listener.Accept()
                            If Not IsRunning() Then Exit While
                            ss.NoDelay = True
                            Using stream As New NetworkStream(ss, False)
                                RunStream(stream)
                            End Using
                        End If
                    Catch ex As Exception
                        If IsRunning() Then
                            ShowErr(ex)
                            Status(11, 12)
                            Thread.Sleep(100)
                        End If
                    Finally
                        ResetPreviewControls()
                        If ss IsNot Nothing Then
                            Try
                                ss.Close()
                            Catch
                            End Try
                            ss = Nothing
                        End If
                        If mBluetoothClient IsNot Nothing Then
                            Try
                                mBluetoothClient.Dispose()
                            Catch
                            End Try
                            mBluetoothClient = Nothing
                        End If
                    End Try
                End While
            End If
        Catch ex As Exception
            If IsRunning() Then ShowErr(ex)
        Finally
            Volatile.Write(serverRunning, False)
            CloseTransport()
            ResetPreviewControls()
            PostUi(Sub()
                       If IsRunning() Then Return
                       tacLinkMethod.Enabled = True
                       btnStartSrv.Text = sStrings(gStringInt, 26)
                       lblCntState.Text = sStrings(gStringInt, 17)
                   End Sub)
        End Try
    End Sub

    Private Sub BeginSession()
        ResetPreviewControls()
        lastSequence = -1
        Status(13, 14)
    End Sub

    Private Sub RunUdp()
        Dim buffer(4095) As Byte
        Dim peer As IPEndPoint = Nothing
        Dim reply As IPEndPoint = Nothing
        Dim lastValid As Long = Stopwatch.GetTimestamp()
        mS_Listener.ReceiveTimeout = 100
        While IsRunning()
            If peer IsNot Nothing AndAlso AgeMs(lastValid) >= TimeoutMs Then
                ResetPreviewControls()
                peer = Nothing
                reply = Nothing
                Status(11, 12)
            End If
            Dim source As EndPoint = New IPEndPoint(IPAddress.Any, 0)
            Dim count As Integer
            Try
                count = mS_Listener.ReceiveFrom(buffer, source)
            Catch ex As SocketException When ex.SocketErrorCode = SocketError.TimedOut OrElse ex.SocketErrorCode = SocketError.WouldBlock OrElse ex.SocketErrorCode = SocketError.ConnectionReset
                Continue While
            End Try
            If Not IsRunning() Then Exit While
            Dim remote As IPEndPoint = DirectCast(source, IPEndPoint)
            Dim payload As String = Encoding.UTF8.GetString(buffer, 0, count).Trim(ChrW(0))
            If Not payload.Contains("@") Then
                Dim fields() As String = payload.Split(":"c)
                Dim address As IPAddress = Nothing
                Dim port As Integer
                If fields.Length = 2 AndAlso IPAddress.TryParse(fields(0), address) AndAlso address.Equals(remote.Address) AndAlso Integer.TryParse(fields(1), port) AndAlso port >= 1 AndAlso port <= 65535 Then
                    ' Legacy Android advertises a separate receive port. Restrict it to the actual sender IP.
                    If peer Is Nothing Then
                        peer = remote
                        reply = New IPEndPoint(remote.Address, port)
                        lastValid = Stopwatch.GetTimestamp()
                        lastSequence = -1
                        ResetPreviewControls()
                    End If
                End If
                Continue While
            End If
            If peer Is Nothing OrElse Not peer.Equals(remote) OrElse Not payload.EndsWith("@", StringComparison.Ordinal) Then Continue While
            For Each frame As String In payload.Split("@"c)
                If Not IsRunning() Then Exit While
                Dim code As Integer
                If ApplyFrame(frame, True, code) Then
                    If lastSequence = code AndAlso AgeMs(lastValid) < TimeoutMs Then
                        lastValid = Stopwatch.GetTimestamp()
                    End If
                    If FeedbackDue() Then
                        Dim ack() As Byte = AckBytes(code)
                        mS_Listener.SendTo(ack, reply)
                    End If
                    StatusConnectedOnce()
                End If
            Next
        End While
    End Sub

    Private connectedShown As Boolean = False
    Private Sub StatusConnectedOnce()
        If Not connectedShown Then
            connectedShown = True
            Status(13, 14)
        End If
    End Sub

    ' RFCOMM uses a dedicated blocking reader. The watchdog closes the client
    ' to unblock a stalled read/write without changing the TCP/UDP paths.
    ' RFCOMM blocking reader; watchdog interrupts stalled I/O.
    Private Sub RunBluetoothStream(ByVal client As BluetoothClient)
        Dim buffer(4095) As Byte
        Dim pending As New StringBuilder()
        Dim discard As Boolean = False
        Dim lastValid As Long = Stopwatch.GetTimestamp()
        Dim timedOut As Integer = 0
        lastSequence = -1
        ResetPreviewControls()
        Using finished As New ManualResetEvent(False)
            Dim watchdog As New Thread(Sub()
                While Not finished.WaitOne(50)
                    If Not IsRunning() OrElse AgeMs(Interlocked.Read(lastValid)) >= TimeoutMs Then
                        Interlocked.Exchange(timedOut, 1)
                        Try
                            client.Dispose()
                        Catch
                        End Try
                        Exit While
                    End If
                End While
            End Sub)
            watchdog.IsBackground = True
            watchdog.Start()
            Try
                Dim stream As System.IO.Stream = client.GetStream()
                While IsRunning() AndAlso Volatile.Read(timedOut) = 0
                    Dim count As Integer = stream.Read(buffer, 0, buffer.Length)
                    If count = 0 Then Exit While
                    For i As Integer = 0 To count - 1
                        If Not IsRunning() OrElse Volatile.Read(timedOut) <> 0 Then Exit For
                        Dim ch As Char = ChrW(buffer(i))
                        If ch = "@"c Then
                            Dim code As Integer
                            If Not discard AndAlso ApplyFrame(pending.ToString(), False, code) Then
                                Interlocked.Exchange(lastValid, Stopwatch.GetTimestamp())
                                If FeedbackDue() Then
                                    Dim ack() As Byte = AckBytes(code)
                                    stream.Write(ack, 0, ack.Length)
                                End If
                                StatusConnectedOnce()
                            End If
                            pending.Clear()
                            discard = False
                        ElseIf ch <> ChrW(0) AndAlso Not discard Then
                            If pending.Length >= MaxFrame Then
                                pending.Clear()
                                discard = True
                            Else
                                pending.Append(ch)
                            End If
                        End If
                    Next
                End While
            Catch ex As Exception
                If IsRunning() Then
                    Dim detail As String = If(Volatile.Read(timedOut) <> 0, "Bluetooth control timeout", "Bluetooth: " & ex.Message)
                    PostUi(Sub() Main_ShowinListBox(detail, ListBox1))
                End If
            Finally
                finished.Set()
                watchdog.Join()
                If IsRunning() Then Status(11, 12)
            End Try
        End Using
    End Sub

    Private Sub RunStream(ByVal stream As System.IO.Stream)
        Dim buffer(4095) As Byte
        Dim pending As New StringBuilder()
        Dim discard As Boolean = False
        Dim lastValid As Long = Stopwatch.GetTimestamp()
        lastSequence = -1
        ResetPreviewControls()
        If stream.CanTimeout Then stream.WriteTimeout = 500
        While IsRunning()
            Dim read = stream.BeginRead(buffer, 0, buffer.Length, Nothing, Nothing)
            Using signal As WaitHandle = read.AsyncWaitHandle
                While Not signal.WaitOne(50)
                    If Not IsRunning() OrElse AgeMs(lastValid) >= TimeoutMs Then Throw New TimeoutException("Control timeout")
                End While
                Dim count As Integer = stream.EndRead(read)
                If count = 0 Then Exit While
                For i As Integer = 0 To count - 1
                    If Not IsRunning() OrElse AgeMs(lastValid) >= TimeoutMs Then Throw New TimeoutException("Control timeout")
                    Dim c As Char = ChrW(buffer(i))
                    If c = "@"c Then
                        Dim code As Integer
                        If Not discard AndAlso ApplyFrame(pending.ToString(), False, code) Then
                            lastValid = Stopwatch.GetTimestamp()
                            If FeedbackDue() Then
                                Dim ack() As Byte = AckBytes(code)
                                stream.Write(ack, 0, ack.Length)
                            End If
                            StatusConnectedOnce()
                        End If
                        pending.Clear()
                        discard = False
                    ElseIf c <> ChrW(0) AndAlso Not discard Then
                        If pending.Length >= MaxFrame Then
                            pending.Clear()
                            discard = True
                        Else
                            pending.Append(c)
                        End If
                    End If
                Next
            End Using
        End While
    End Sub

    Private compactFeedback As Boolean = False
    Private feedbackHz As Integer = 0
    Private lastFeedbackTick As Long = 0

    Private Function FeedbackDue() As Boolean
        If feedbackHz = 0 OrElse lastFeedbackTick = 0 OrElse AgeMs(lastFeedbackTick) >= 1000.0 / feedbackHz Then
            lastFeedbackTick = Stopwatch.GetTimestamp()
            Return True
        End If
        Return False
    End Function

    Private Function AckBytes(ByVal code As Integer) As Byte()
        Dim force As Integer = Interlocked.Exchange(mFFBData, 0)
        If Not Volatile.Read(mFlag_FFB) Then force = 0
        Dim data() As Byte = Encoding.UTF8.GetBytes("OK:FF=" & force.ToString(CultureInfo.InvariantCulture) & ",CC=" & code.ToString(CultureInfo.InvariantCulture) & "@")
        If Not compactFeedback Then Array.Resize(data, 64)
        Return data
    End Function

    Private Function ReadInt(ByVal fields As Dictionary(Of String, String), ByVal key As String, ByVal lo As Integer, ByVal hi As Integer, ByRef value As Integer) As Boolean
        Dim raw As String = Nothing
        Return fields.TryGetValue(key, raw) AndAlso Integer.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, value) AndAlso value >= lo AndAlso value <= hi
    End Function

    Private lastVJoyErrorTick As Long

    Private Function ApplyFrame(ByVal frame As String, ByVal udp As Boolean, ByRef code As Integer) As Boolean
        If frame.Length = 0 OrElse frame.Length > MaxFrame Then Return False
        Dim fields As New Dictionary(Of String, String)(StringComparer.Ordinal)
        For Each item As String In frame.Split(","c)
            Dim pair() As String = item.Split("="c)
            If pair.Length <> 2 OrElse fields.ContainsKey(pair(0)) Then Return False
            fields.Add(pair(0), pair(1))
        Next
        Dim rawAngle As String = Nothing
        Dim a As Double
        Dim t, b, c, h, up, down, mode, stepSize As Integer
        If Not fields.TryGetValue("A", rawAngle) OrElse Not Double.TryParse(rawAngle, NumberStyles.Float, CultureInfo.InvariantCulture, a) OrElse Double.IsNaN(a) OrElse Double.IsInfinity(a) OrElse Math.Abs(a) > 100000 Then Return False
        If Not ReadInt(fields, "T", 0, 100, t) OrElse Not ReadInt(fields, "B", 0, 100, b) OrElse Not ReadInt(fields, "C", 0, 100, c) OrElse Not ReadInt(fields, "H", 0, 100, h) OrElse Not ReadInt(fields, "Gu", 0, 1, up) OrElse Not ReadInt(fields, "Gd", 0, 1, down) OrElse Not ReadInt(fields, "TB", 1, 2, mode) OrElse Not ReadInt(fields, "TS", 0, 32768, stepSize) OrElse Not ReadInt(fields, "CC", 0, Integer.MaxValue, code) Then Return False
        If udp AndAlso lastSequence >= 0 Then
            ' Legacy CC wraps at 999999; new Android increments a signed Int.
            If code <= lastSequence AndAlso Not (lastSequence >= 999900 AndAlso lastSequence <= 999999 AndAlso code < 100) Then Return False
            If lastSequence < 100 AndAlso code >= 999900 AndAlso code <= 999999 Then Return False
        End If
        If Not IsRunning() Then Return False
        Angle = a
        Throttle = t
        Brake = b
        Clutch = c
        HandBrake = h
        sGearUp = up
        sGearDn = down
        sTBType = mode
        sTBSkip = stepSize
        sCheckCode = code
        If Not js_update("UPDATE") Then
            If AgeMs(lastVJoyErrorTick) >= 1000 OrElse lastVJoyErrorTick = 0 Then
                lastVJoyErrorTick = Stopwatch.GetTimestamp()
                ShowOutput("WRITE FAILED")
                Dim deviceStatus As String = vJoy.GetVJDStatus(CUInt(ReportId)).ToString()
                PostUi(Sub() Main_ShowinListBox("vJoy update failed; device " & ReportId.ToString() & ": " & deviceStatus & "; control not applied.", ListBox1))
            End If
            Return False
        End If
        lastSequence = code
        ' Opt-in on every valid frame; legacy clients retain padded per-frame ACKs.
        Dim pv As Integer
        Dim requestedHz As Integer
        Dim nextCompact As Boolean = ReadInt(fields, "PV", 2, 2, pv)
        Dim nextHz As Integer = 0
        If nextCompact AndAlso ReadInt(fields, "AF", 0, 100, requestedHz) Then nextHz = If(requestedHz = 0, 0, Math.Max(5, requestedHz))
        If compactFeedback <> nextCompact OrElse feedbackHz <> nextHz Then lastFeedbackTick = 0
        compactFeedback = nextCompact
        feedbackHz = nextHz
        If Volatile.Read(mFlag_DataChange) AndAlso AgeMs(lastUiTick) >= 50 AndAlso Interlocked.CompareExchange(uiPending, 1, 0) = 0 Then
            lastUiTick = Stopwatch.GetTimestamp()
            Dim angleText As String = a.ToString("0.00", CultureInfo.InvariantCulture)
            Dim forceText As String = Interlocked.CompareExchange(mFFBData, 0, 0).ToString()
            Dim blockText As String = Interlocked.CompareExchange(feedbackBlock, 0, 0).ToString()
            PostUi(Sub()
                       Try
                           If IsRunning() Then
                               lblSteering.Text = angleText
                               lblMG.Text = forceText
                               lblEBI.Text = blockText
                           End If
                       Finally
                           Interlocked.Exchange(uiPending, 0)
                       End Try
                   End Sub)
        End If
        Return True
    End Function

    Dim mFlag_DataChange As Boolean = False

    Public Sub Child_ShowData(ByVal i As Integer)

        Try
            'While (1)
            Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), Format(Angle, "0.00").ToString, lblSteering)

            'Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), tmpBrake.ToString, lblBrake)
            'Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), tmpThrottle.ToString, lblThrottle)
            'Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), HandBrake.ToString, lblBrake)
            'Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), Clutch.ToString, lblThrottle)
            'Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), sGearDn.ToString, lblGearDown)
            'Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), sGearUp.ToString, lblGearUp)

            'Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), Format(XTotalMove, "0.00").ToString, lblSteerData)
            'Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), Format(ShakeRange, "0.00").ToString, lblShakeRange)
            'Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), Format(SingleX, "0.00").ToString, lblSteerRatio)
            'End While
        Catch ex As Exception

        End Try

    End Sub

    Private Function GetPort() As Integer
        GetPort = 5050
    End Function

    Private Sub Main_ShowinListBox(ByVal TmpStr As String, ByRef LBox As ListBox)
        While LBox.Items.Count >= 500
            LBox.Items.RemoveAt(0)
        End While
        LBox.Items.Add(TmpStr)
        LBox.Items.Add("")
        LBox.SelectedIndex = LBox.Items.Count - 1

    End Sub

    Private Sub Main_ShowinTextBox(ByVal TmpStr As String, ByRef TBox As Object)
        Try
            TBox.Text = TmpStr

        Catch ex As Exception

        End Try

    End Sub




    Private Sub btnStartSrv_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btnStartSrv.Click
        If IsRunning() Then
            If rtcWindow IsNot Nothing Then
                PauseDriving()
                Return
            End If
            StopServer()
            btnStartSrv.Text = sStrings(gStringInt, 26)
            lblCntState.Text = sStrings(gStringInt, 17)
            Return
        End If
        If mT_Listener IsNot Nothing AndAlso mT_Listener.IsAlive Then Return
        If Not driverReady Then
            Main_ShowinListBox(sStrings(gStringInt, 9), ListBox1)
            Return
        End If
        mConnectMode = If(tacLinkMethod.SelectedTab Is TabPage2, 1, 0)
        mFlag_TCP = optTCP.Checked
        If mConnectMode = 1 AndAlso optWebRTC.Checked Then
            If rtcWindow Is Nothing Then OpenRtc()
            If rtcWindow IsNot Nothing Then StartDriving()
            Return
        End If
        Try
            InitSingleX = CDbl(vJoyAxisMax) / WheelMaxAngle
            SingleX = InitSingleX
            ShakeRange = 0
            ResetPreviewControls()
            If mConnectMode = 0 Then
                mBluetoothListener = New BluetoothListener(BluetoothService.SerialPort)
                mBluetoothListener.Start()
            Else
                Dim bindIP As IPAddress = Nothing
                If Not IPAddress.TryParse(IPData(1).IP, bindIP) OrElse bindIP.AddressFamily <> AddressFamily.InterNetwork Then Throw New ArgumentException(sStrings(gStringInt, 16))
                IPData(1).Port = If(mFlag_TCP, 5050, 5051)
                mS_Listener = New Socket(AddressFamily.InterNetwork, If(mFlag_TCP, SocketType.Stream, SocketType.Dgram), If(mFlag_TCP, ProtocolType.Tcp, ProtocolType.Udp))
                mS_Listener.Bind(New IPEndPoint(bindIP, IPData(1).Port))
                If mFlag_TCP Then mS_Listener.Listen(4)
                ' Discovery uses the same interface as the control listener.
                StartPreviewDiscovery(IPData(1).Port, If(mFlag_TCP, "TCP", "UDP"))
            End If
            tacLinkMethod.Enabled = False
            Volatile.Write(serverRunning, True)
            btnStartSrv.Text = sStrings(gStringInt, 32)
            lblCntState.Text = sStrings(gStringInt, 11)
            mT_Listener = New Thread(AddressOf RunServer)
            mT_Listener.IsBackground = True
            mT_Listener.Start()
            Main_ShowinListBox(sStrings(gStringInt, 18), ListBox1)
        Catch ex As Exception
            StopServer()
            btnStartSrv.Text = sStrings(gStringInt, 26)
            ShowErr(ex)
        End Try
    End Sub

    Private Sub btnDRatio_Click(sender As Object, e As EventArgs) Handles btnDRatio.Click
        Try
            Dim ratio As Double
            If Not Double.TryParse(tboxDRatio.Text, NumberStyles.Float, CultureInfo.CurrentCulture, ratio) OrElse Double.IsNaN(ratio) OrElse Double.IsInfinity(ratio) OrElse ratio < 0 OrElse ratio > 10 Then Throw New ArgumentException("Ratio must be between 0 and 10")
            Interlocked.Exchange(DRatio, ratio)
            Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 33) & DRatio, ListBox1)
        Catch ex As Exception
            ShowErr(ex)
        End Try
    End Sub

    Private rememberMode As Boolean = False
    Private Shared Function ModePath() As String
        Return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WheelSimu", "connection-mode.txt")
    End Function

    Private Sub RestoreMode(sender As Object, e As EventArgs) Handles MyBase.Shown
        Try
            Dim path = ModePath()
            If Not System.IO.File.Exists(path) Then Return
            Dim mode = System.IO.File.ReadAllText(path).Trim()
            Select Case mode
                Case "Bluetooth"
                    ' Keep the existing startup fallback to Wi-Fi when Bluetooth is unavailable.
                    Return
                Case "UDP", "TCP", "WebRTC"
                    tacLinkMethod.SelectedTab = TabPage2
                    Select Case mode
                        Case "TCP"
                            optTCP.Checked = True
                        Case "WebRTC"
                            optWebRTC.Checked = True
                            OpenRtc()
                        Case Else
                            optUDP.Checked = True
                    End Select
            End Select
        Catch ex As Exception
            System.Diagnostics.Debug.WriteLine(ex.Message)
        Finally
            rememberMode = True
        End Try
    End Sub

    Private Sub RememberConnection(sender As Object, e As EventArgs) Handles tacLinkMethod.SelectedIndexChanged, optUDP.CheckedChanged, optTCP.CheckedChanged, optWebRTC.CheckedChanged
        If Not rememberMode OrElse Disposing OrElse IsDisposed OrElse tacLinkMethod.SelectedIndex < 0 Then Return
        If TypeOf sender Is System.Windows.Forms.RadioButton AndAlso Not DirectCast(sender, System.Windows.Forms.RadioButton).Checked Then Return
        Try
            Dim mode As String = If(tacLinkMethod.SelectedTab Is TabPage1, "Bluetooth", If(optWebRTC.Checked, "WebRTC", If(optTCP.Checked, "TCP", "UDP")))
            Dim path = ModePath()
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path))
            System.IO.File.WriteAllText(path, mode)
        Catch ex As Exception
            System.Diagnostics.Debug.WriteLine(ex.Message)
        End Try
    End Sub

    Private Sub NetworkTabChanged(sender As Object, e As EventArgs) Handles tacLinkMethod.SelectedIndexChanged
        If IsRunning() Then Return
        mConnectMode = If(tacLinkMethod.SelectedIndex = 1, 1, 0)
        If mConnectMode <> 1 Then
            CloseRtc()
        ElseIf optWebRTC IsNot Nothing AndAlso optWebRTC.Checked Then
            OpenRtc()
        End If
    End Sub

    Private Sub WifiProtocolChanged(sender As Object, e As EventArgs) Handles optWebRTC.CheckedChanged
        Dim pairing = optWebRTC.Checked
        tboxIP.Visible = Not pairing
        btnIP.Visible = Not pairing
        lblNetMode.Visible = pairing
        If Not pairing AndAlso Not IsRunning() Then CloseRtc()
    End Sub

    Private Sub Form_FormClosing(ByVal sender As System.Object, ByVal e As System.Windows.Forms.FormClosingEventArgs) Handles MyBase.FormClosing
        StopServer()
        If mT_Listener IsNot Nothing AndAlso mT_Listener.IsAlive Then
            e.Cancel = True
            Return
        End If
        If driverReady AndAlso Not System.IO.File.Exists(ModePath()) Then RememberConnection(Me, EventArgs.Empty)
        rememberMode = False
        If ReportId > 0 Then vJoy.RelinquishVJD(CUInt(ReportId))
    End Sub

    'Private Sub btnSetSingleX_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
    '    SingleX = Val(tboxSetSingleX.Text)
    '    If SingleX < 0 Then SingleX = 0
    'End Sub

    Private Sub btnIP_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btnIP.Click
        If IsRunning() OrElse (mT_Listener IsNot Nothing AndAlso mT_Listener.IsAlive) Then Return
        Dim address As IPAddress = Nothing
        If Not IPAddress.TryParse(tboxIP.Text.Trim(), address) OrElse address.AddressFamily <> AddressFamily.InterNetwork Then
            Main_ShowinListBox(sStrings(gStringInt, 16), ListBox1)
            Return
        End If
        If mConnectMode <> 1 Then
            mConnectMode = 1
            Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 44), ListBox1)
        End If
        IPData(1).IP = address.ToString()
        Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 20) & IPData(1).IP, ListBox1)
    End Sub

    'Private Sub btnSetSR_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
    '    ShakeRange = Val(tboxSetSR.Text)
    '    If ShakeRange < 0 Then ShakeRange = 0
    'End Sub

    Private Sub btnTest_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btnTest.Click
        Volatile.Write(mFlag_DataChange, Not Volatile.Read(mFlag_DataChange))
        If mFlag_DataChange Then
            fullLogHeight = ListBox1.Height
            ListBox1.Height = fullLogHeight - outputLine.Height
            outputLine.SetBounds(ListBox1.Left, ListBox1.Bottom, ListBox1.Width, fullLogHeight - ListBox1.Height)
            outputLine.Text = If(gStringInt = 1, "等待操控数据…", "Waiting for control data...")
            outputLine.Visible = True
            lastOutputTick = 0
        Else
            outputLine.Visible = False
            ListBox1.Height = fullLogHeight
        End If
        'Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 21) & IIf(mFlag_DataChange = True, sStrings(gStringInt, 22), sStrings(gStringInt, 23)), ListBox1)
        btnTest.Text = sStrings(gStringInt, 21) & IIf(mFlag_DataChange = True, sStrings(gStringInt, 22), sStrings(gStringInt, 23))

    End Sub


    Private Sub FfbFunction1(ByVal data As System.IntPtr, ByVal userData As Object)
        Try
            Dim effect As FFB_EFF_CONSTANT
            If IsRunning() AndAlso Volatile.Read(mFlag_FFB) AndAlso vJoy.Ffb_h_Eff_Constant(data, effect) = 0 Then
                Interlocked.Exchange(mFFBData, CInt(effect.Magnitude))
                Interlocked.Exchange(feedbackBlock, CInt(effect.EffectBlockIndex))
            End If
        Catch ex As Exception
        End Try
    End Sub

    Private Sub btn_FFB_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_FFB.Click
        Try
            Volatile.Write(mFlag_FFB, Not Volatile.Read(mFlag_FFB))
            If Not mFlag_FFB Then Interlocked.Exchange(mFFBData, 0)
            If mFlag_FFB Then
                btn_FFB.Text = sStrings(gStringInt, 24)
            Else
                btn_FFB.Text = sStrings(gStringInt, 25)
            End If

        Catch ex As Exception

        End Try
    End Sub



    'bluetooth
    Dim mBluetoothClient As InTheHand.Net.Sockets.BluetoothClient
    Dim mBluetoothListener As BluetoothListener
    'Dim mIsBluetoothConnected As Boolean

    Private Sub BluetoothMain(sender As Object, e As EventArgs) Handles btnBluetooth.Click
        If IsRunning() OrElse (mT_Listener IsNot Nothing AndAlso mT_Listener.IsAlive) Then Return
        mConnectMode = 0
        Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 43), ListBox1)
    End Sub

    'BluetoothService
    Private Sub InitialBluetooth()

        Dim mGUID As Guid = BluetoothService.SerialPort

        Try

            mBluetoothListener = New BluetoothListener(mGUID)
            mBluetoothListener.Start()

        Catch ex As Exception
            ShowErr(ex)
        End Try
    End Sub



    'Private Sub getDevice()
    '    Dim bluetoothListener As BluetoothListener

    '    Try
    '        Console.WriteLine("Finding Devides...")

    '        Dim cli As BluetoothClient = New BluetoothClient
    '        Dim devices As IReadOnlyCollection(Of BluetoothDeviceInfo) = cli.DiscoverDevices()
    '        For Each device As BluetoothDeviceInfo In devices  '设备搜寻           

    '            '//device.Update();
    '            device.Refresh()
    '            If device.DeviceName = "HaoPro 2S" Then


    '                Console.WriteLine("Connecting...")

    '                If Not device.Connected Then
    '                    Dim mGUID As Guid = BluetoothService.SerialPort 'Guid.Parse("00001101-0000-1000-8000-00805F9B34FB")


    '                    'cli.Connect(device.DeviceAddress, mGUID)   'BluetoothService.SerialPort
    '                    'Console.WriteLine("Connected!")

    '                    bluetoothListener = New BluetoothListener(mGUID)
    '                    bluetoothListener.Start()
    '                    bluetoothClient = bluetoothListener.AcceptBluetoothClient()

    '                    'bluetoothClient = cli
    '                    ReceiveData()

    '                Else
    '                    Console.WriteLine("Has Been Connected!")
    '                End If


    '                Exit For
    '            End If
    '        Next

    '        'Return True
    '    Catch ex As Exception
    '        Console.WriteLine("Failed:" + ex.Message)
    '    End Try

    'End Sub

    'Private Sub ReceiveData()


    '    Try
    '        isConnected = bluetoothClient.Connected
    '        While isConnected

    '            Dim receive As String = String.Empty

    '            Dim peerStream As NetworkStream = bluetoothClient.GetStream()
    '            Dim buffer(255) As Byte
    '            peerStream.Read(Buffer, 0, 255)
    '            receive = Encoding.UTF8.GetString(Buffer).ToString().Replace("\0", "")

    '            ' //Console.ReadKey();
    '            Console.Write(receive)

    '            'send

    '            Dim sendstr As String = "ok!"
    '            Dim byteArray() As Byte = System.Text.Encoding.ASCII.GetBytes(sendstr)
    '            bluetoothClient.GetStream.Write(byteArray, 0, byteArray.Length)

    '        End While
    '    Catch ex As Exception
    '        Console.Write("Error:" + ex.Message)

    '    End Try

    'End Sub


End Class

