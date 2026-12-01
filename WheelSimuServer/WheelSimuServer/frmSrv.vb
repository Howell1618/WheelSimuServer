Imports System.Reflection, System.Threading, System.ComponentModel, System.Runtime.InteropServices
Imports System
Imports System.Net
Imports System.Net.Sockets
Imports System.Text
Imports vJoyInterfaceWrap.vJoy
Imports NetFwTypeLib
Imports InTheHand.Net.Bluetooth
Imports InTheHand.Net.Sockets

Public Class frmSrv

    Dim mS_Listener As Socket
    Dim mT_Listener As Thread
    'Dim mT_Shower As Thread
    Dim ss As Socket
    Dim mFlag_TCP As Boolean = False
    Dim mUdpSender As New UdpClient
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
            '清除残余进程
            PIDList = ProcessPidOnly("WheelSimu Server").Split(";")
            MyPID = Process.GetCurrentProcess.Id
            For Each pid In PIDList
                If pid <> "" AndAlso pid <> MyPID Then
                    Process.GetProcessById(pid).Kill()
                End If
            Next

            btnStartSrv.Text = sStrings(gStringInt, 26)
            btn_FFB.Text = IIf(mFlag_FFB = True, sStrings(gStringInt, 24), sStrings(gStringInt, 25))
            btnIP.Text = sStrings(gStringInt, 27)
            btnTest.Text = sStrings(gStringInt, 21) & IIf(mFlag_DataChange = True, sStrings(gStringInt, 22), sStrings(gStringInt, 23))
            lblCntState.Text = sStrings(gStringInt, 29)
            gboxNetwork.Text = sStrings(gStringInt, 35)
            gboxGame.Text = sStrings(gStringInt, 36)
            gboxData.Text = sStrings(gStringInt, 37)
            lblSwitchTestMode.Text = sStrings(gStringInt, 38)
            lblNetMode.Text = sStrings(gStringInt, 39)



            'WIFI方式初始化
            IPData(0) = New IPFormat(0)
            IPData(1) = New IPFormat(0)


            IPData(1).IP = System.Net.Dns.GetHostAddresses(strHostName).GetValue(1).ToString()  '获取本机IP地址
            '取得默认网关不为空的IPv4地址
            Dim i As Integer
            For Each item In System.Net.Dns.GetHostAddresses(strHostName)
                If item.ToString().Length <= 15 AndAlso item.ToString().Length >= 7 AndAlso Not item.ToString().EndsWith(".1") Then
                    i = IPData(1).PotentialIP.Length
                    ReDim Preserve IPData(1).PotentialIP(i)
                    IPData(1).PotentialIP(i - 1) = item.ToString()
                    'Exit For
                End If
            Next
            IPData(1).IP = IPData(1).PotentialIP(0)

            If IPData(1).IP.Length <= 15 AndAlso IPData(1).IP.Length >= 7 Then
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 2) & IPData(1).IP, ListBox1)

                If IPData(1).PotentialIP.Length > 2 Then
                    For i = 1 To IPData(1).PotentialIP.Length - 2
                        Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 42) & IPData(1).PotentialIP(i), ListBox1)
                    Next
                    tboxIP.Text = IPData(1).PotentialIP(1)
                End If

            Else
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 3) & IPData(1).IP, ListBox1)
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 4), ListBox1)
            End If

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

            vJoy.FfbRegisterGenCB(AddressOf FfbFunction1, Nothing)

            Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 10), ListBox1)
            'vvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvv

            '--------bluetooth
            If InitBluetooth() = True AndAlso mConnectMode = 0 Then
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 43), ListBox1)
            Else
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
            Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 46) & btinfo.Name, ListBox1)
            InitBluetooth = True
        Catch ex As Exception
            InitBluetooth = False
            ShowErr(ex)
        End Try
    End Function

    Private Sub ShowErr(ByRef ex)
        Dim StackFrame As New StackFrame()
        Dim MethodBase As MethodBase = StackFrame.GetMethod()
        Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), MethodBase.Name & ": " & ex.Message, ListBox1)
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
    Private Function js_update(ByVal Action As String) As Boolean
        Dim Report As vJoyInterfaceWrap.vJoy.JoystickState
        Dim ButtonCount As Integer = 2
        Dim TmpButton(ButtonCount) As Integer


        Try
            ' If no target selected then NO-OP
            If vJoyDeviceList.SelectedIndex = -1 Then
                Err.Raise(5, "vJoy", sStrings(gStringInt, 7))
            End If

            ' Report Id
            Report.bDevice = vJoyDeviceList.SelectedItem.ToString()

            Select Case Action

                Case "UPDATE"
                    ' Axes
                    'Value in the range 0x1-0x8000
                    If sTBType = 1 Then
                        '非线性

                        tmpBrake = Brake * (tmpBrake + sTBSkip)
                        tmpThrottle = Throttle * (tmpThrottle + sTBSkip)
                        tmpHandBrake = HandBrake * (tmpHandBrake + sTBSkip)
                        tmpClutch = Clutch * (tmpClutch + sTBSkip)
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

                    Report.AxisX = 16384 + XTotalMove * SingleX * DRatio  '(vJoyAxisMax /2) + (CInt(Angle) - WheelOffset) * SingleX
                    If Report.AxisX > vJoyAxisMax Then
                        Report.AxisX = vJoyAxisMax
                    ElseIf Report.AxisX < -vJoyAxisMax Then
                        Report.AxisX = -vJoyAxisMax
                    End If
                    Report.AxisY = tmpThrottle
                    Report.AxisZ = tmpBrake
                    Report.AxisXRot = tmpHandBrake
                    Report.AxisYRot = tmpClutch


                    'Buttons   Button1按下 0001 - Button1弹起 0000
                    If (sGearUp = 1) Then TmpButton(0) = 1 Else TmpButton(0) = 0 '升档
                    If (sGearDn = 1) Then TmpButton(1) = 1 Else TmpButton(1) = 0 '降档

                Case "INIT"
                    ' Axes
                    Report.AxisX = 0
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
            vJoy.UpdateVJD(ReportId, Report)
            js_update = True


        Catch ex As Exception
            js_update = False
            ShowErr(ex)
        End Try

    End Function

    'vvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvv

    '服务端

    Dim LastStr As String
    Public Sub Child_WaitData(ByVal i As Integer)
        Dim localEndPoint As IPEndPoint
        Try
            If mConnectMode = 0 Then
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 45), ListBox1)
                InitialBluetooth()

            Else
                IPData(i).Port = GetPort()
                If mFlag_TCP Then
                    mS_Listener = New Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) '使用TCP协议
                    localEndPoint = New IPEndPoint(IPAddress.Parse(IPData(i).IP), IPData(i).Port) ' 指定IP和Port (应该是本机IP)
                Else
                    mS_Listener = New Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) '使用UDP协议
                    IPData(i).Port += 1
                    localEndPoint = New IPEndPoint(IPAddress.Parse(IPData(i).IP), IPData(i).Port) ' 指定IP和Port (应该是本机IP) 5050用不了？
                End If

                mS_Listener.Bind(localEndPoint)  ' 绑定到该Socket


                If mFlag_TCP Then
                    mS_Listener.Listen(10)  ' 侦听，同时最多接受100个连接   tcp
                Else
                    Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 34) & IPData(i).IP & ":" & CStr(IPData(i).Port), ListBox1)
                End If

            End If

            Child_CreateNewThreadToAwaitMsg()


        Catch ex As Exception

            TryTimes += 1
            If TryTimes > 10 Then
                '防止一直开不起一直在exception循环
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 40), ListBox1)
                Return
            End If

            '如果是手机端自行中断，则建立新的线程等待连接 (或UDP模式找不到Port)
            If Not mFlag_TCP OrElse (Not btnStartSrv.Text = sStrings(gStringInt, 26) AndAlso mFlag_Close = False) Then
                If mConnectMode = 0 Then
                    mBluetoothListener.Dispose()
                Else
                    mS_Listener.Dispose()
                End If

                mT_Listener = New Thread(AddressOf Child_WaitData) '建立新的线程
                mT_Listener.Start(1)  '启动线程
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinTextBox), sStrings(gStringInt, 11), lblCntState)
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 12), ListBox1)
                TryTimes = 0
            End If


        End Try
    End Sub


    Private Sub Child_CreateNewThreadToAwaitMsg()
        Dim mT_AwaitMsg As Thread

        Try
            mT_AwaitMsg = New Thread(AddressOf Child_AwaitMsg)
            mT_AwaitMsg.Start()

        Catch ex As Exception

        End Try
    End Sub

    Private Sub Child_AwaitMsg()


        Dim TmpStr As String
        Dim RcvStr As String
        Dim bytes() As Byte ' 用来存储接收到的字节
        Dim SplitFlag As Integer
        Dim result As Integer
        Dim NumGet As Integer

        'bluetooth
        Dim peerStream As NetworkStream


        Try
            If mConnectMode = 0 Then

                mBluetoothClient = mBluetoothListener.AcceptBluetoothClient() '等待手机蓝牙连接
                'mIsBluetoothConnected = mBluetoothClient.Connected '断了自动退出，不用检测

            ElseIf mFlag_TCP Then
                ss = mS_Listener.Accept()  '若接收到,则创建一个新的Socket与之连接
                ss.ReceiveTimeout = 5000    'tcp
            Else
                ss = mS_Listener

                'While (Not mUdpConnected)
                '首条信息内容是IP和端口
                ReDim bytes(255)
                NumGet = ss.Receive(bytes)
                TmpStr = Encoding.UTF8.GetString(bytes, 0, NumGet)
                If TmpStr.Contains(":") Then
                    mUdpRemoteHost = TmpStr.Split(":")(0)
                    mUdpRemotePort = TmpStr.Split(":")(1)
                    mUdpRemotePoint = New IPEndPoint(IPAddress.Parse(mUdpRemoteHost), mUdpRemotePort)
                    'ss.Connect(mUdpRemotePoint)
                    mUdpConnected = True
                    Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 41), ListBox1)
                End If


                ' End While
            End If

            Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinTextBox), sStrings(gStringInt, 13), lblCntState)
            Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 14), ListBox1)

            While (True)
                ReDim bytes(255)
                If mConnectMode = 0 Then
                    peerStream = mBluetoothClient.GetStream()
                    NumGet = peerStream.Read(bytes, 0, 255)

                Else
                    NumGet = ss.Receive(bytes)  ' 接收数据，若用ss.send(Byte()),则发送数据

                End If

                TmpStr = Encoding.UTF8.GetString(bytes, 0, NumGet)  '微信官方文档指明使用 UTF-8 编码
                TmpStr = Trim(Replace(TmpStr, Chr(0), ""))  '过滤0在前面/后面
                TmpStr = LastStr & TmpStr '将上一条不完全的信息合并

                LastStr = ""

                SplitFlag = InStr(TmpStr, "@")
                Do Until SplitFlag = 0
                    RcvStr = Mid(TmpStr, 1, SplitFlag - 1)
                    Call ProcessStr(RcvStr)
                    'ShowStr = DirectCast((ss.RemoteEndPoint), System.Net.IPEndPoint).ToString & " ：" & RcvStr
                    'Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), RcvStr, ListBox1)   'DEBUG 将收到的控制信号显示到ListBox上

                    'Count += 1
                    TmpStr = Mid(TmpStr, SplitFlag + 1)
                    SplitFlag = InStr(TmpStr, "@")
                Loop
                '256字节塞满了就不会有asc="0"空字符，如果没满就会出现，过滤掉控制符

                LastStr = Trim(Replace(TmpStr, Chr(0), ""))

                '回复
                bytes = Encoding.UTF8.GetBytes("OK:" & "FF=" & mFFBData & ",CC=" & sCheckCode & "@")
                mFFBData = 0
                ReDim Preserve bytes(63)
                If mConnectMode = 0 Then
                    mBluetoothClient.GetStream.Write(bytes, 0, bytes.Length)

                ElseIf mFlag_TCP Then
                    result = ss.Send(bytes)
                ElseIf mUdpConnected Then
                    result = mUdpSender.Send(bytes, bytes.Length, mUdpRemotePoint)
                End If

            End While

        Catch ex As Exception
            TmpStr = ex.Message
            '如果是手机端自行中断，则建立新的线程等待连接
            If Not btnStartSrv.Text = sStrings(gStringInt, 26) AndAlso mFlag_Close = False Then
                If mConnectMode = 0 Then
                    mBluetoothListener.Dispose()
                Else
                    mS_Listener.Dispose()
                End If
                mT_Listener = New Thread(AddressOf Child_WaitData) '建立新的线程
                mT_Listener.Start(1)  '启动线程
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinTextBox), sStrings(gStringInt, 11), lblCntState)
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 12), ListBox1)
            End If

        End Try

    End Sub


    Private Sub ProcessStr(ByVal RcvStr As String)

        Dim array() As String


        Try
            '接收手机信号
            array = RcvStr.Split(",")
            For Each tmpdata In array
                If tmpdata.StartsWith("A=") Then              '
                    Angle = Format(Val(Mid(tmpdata, 3)), "0.00")  '转向 
                ElseIf tmpdata.StartsWith("T=") Then
                    Throttle = Val(Mid(tmpdata, 3))               '油门
                ElseIf tmpdata.StartsWith("B=") Then              '
                    Brake = Val(Mid(tmpdata, 3))                  '刹车
                ElseIf tmpdata.StartsWith("C=") Then
                    Clutch = Val(Mid(tmpdata, 3))                 '离合
                ElseIf tmpdata.StartsWith("H=") Then              '
                    HandBrake = Val(Mid(tmpdata, 3))              '手刹
                ElseIf tmpdata.StartsWith("Gu=") Then             '
                    sGearUp = Val(Mid(tmpdata, 4))                '升挡
                ElseIf tmpdata.StartsWith("Gd=") Then             '
                    sGearDn = Val(Mid(tmpdata, 4))                '降挡
                    'ElseIf tmpdata.StartsWith("G=") Then              '
                    '    sGear = Val(Mid(tmpdata, 3))                  '换挡
                    'ElseIf tmpdata.StartsWith("S=") Then              '
                    '    sSet = Val(Mid(tmpdata, 3))                   '设置灵敏度

                    'ElseIf tmpdata.StartsWith("SR=") Then             '
                    '    sSetSR = Val(Mid(tmpdata, 4))                 '设置抖动值

                    'ElseIf tmpdata.StartsWith("C=") Then              '
                    '    sClearAngle = Val(Mid(tmpdata, 3))            '键鼠:回正方向  vJoy:偏移补偿
                ElseIf tmpdata.StartsWith("TB=") Then             '
                    sTBType = Val(Mid(tmpdata, 4))
                ElseIf tmpdata.StartsWith("TS=") Then             '
                    sTBSkip = Val(Mid(tmpdata, 4))
                ElseIf tmpdata.StartsWith("CC=") Then             '
                    sCheckCode = Val(Mid(tmpdata, 4))
                End If
            Next


            '输出控制信号

            '^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^
            '------------------------------使用vJoy输出控制信号--------------------------

            ''调节转向比

            'If sSet <> 0 AndAlso sSet <> TmpSet Then
            '    SingleX += sSet * 0.5
            'End If
            'TmpSet = sSet

            ''调节抖动值

            'If sSetSR <> 0 AndAlso sSetSR <> TmpSetSR Then
            '    ShakeRange += sSetSR * 0.01
            'End If
            'TmpSetSR = sSetSR

            If Not js_update("UPDATE") Then
                Err.Raise(6, "vJoy", sStrings(gStringInt, 15))
            End If

            'vvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvv

            'Static ffff As Boolean = False     'AndAlso Not ffff
            If mFlag_DataChange Then
                'mT_Shower = New Thread(AddressOf Child_ShowData) '建立新的线程
                'mT_Shower.Start(1)  '启动线程
                'ffff = True
                Child_ShowData(1) '减少CPU占用: while循环线程 30%，  一次性线程 11% ， 现在 3%
            End If


        Catch ex As Exception
            ShowErr(ex)
        End Try

    End Sub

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
        LBox.Items.Add(TmpStr)
        LBox.Items.Add("")
        LBox.SelectedIndex = LBox.Items.Count - 1

    End Sub

    Private Sub Main_ShowinTextBox(ByVal TmpStr As String, ByRef TBox As Object)
        Try
            TBox.Text = TmpStr
            Application.DoEvents()
        Catch ex As Exception

        End Try

    End Sub


    Private Sub AddWindowsDefender() 'As Integer
        Dim netFwMgr As INetFwMgr = Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwMgr"))
        Dim app As INetFwAuthorizedApplication = Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwAuthorizedApplication"))

        '需要以管理员身份运行
        Try
            app.Name = Application.ProductName
            app.ProcessImageFileName = Application.ExecutablePath
            app.Enabled = True
            netFwMgr.LocalPolicy.CurrentProfile.AuthorizedApplications.Add(app)

        Catch ex As Exception
            ShowErr(ex)
        End Try

    End Sub

    Private Sub btnStartSrv_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btnStartSrv.Click
        Try

            If mConnectMode = 1 AndAlso IPData(1).IP.Length > 15 Then
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 16), ListBox1)
                Exit Sub
            End If


            If btnStartSrv.Text = sStrings(gStringInt, 26) Then
                btnStartSrv.Text = sStrings(gStringInt, 32)

                '添加 Windows defender 规则
                AddWindowsDefender()

                InitSingleX = (vJoyAxisMax / WheelMaxAngle)
                XTotalMove = 0
                ShakeRange = 0

                SingleX = InitSingleX

                mT_Listener = New Thread(AddressOf Child_WaitData) '建立新的线程
                mT_Listener.Start(1)  '启动线程

                lblCntState.Text = sStrings(gStringInt, 11)
                'If mFlag_TCP Then
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 18), ListBox1)
                'End If

            Else
                btnStartSrv.Text = sStrings(gStringInt, 26)
                lblCntState.Text = sStrings(gStringInt, 17)
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 19), ListBox1)

                mUdpConnected = False

                If mConnectMode = 0 Then
                    mBluetoothListener.Dispose()

                Else
                    mS_Listener.Dispose()
                    mS_Listener.Close()  '关闭Socket
                End If

                mT_Listener.Abort(1)



                TryTimes -= 1

            End If

        Catch ex As Exception
            ShowErr(ex)
        End Try

    End Sub

    Private Sub btnDRatio_Click(sender As Object, e As EventArgs) Handles btnDRatio.Click
        Try
            DRatio = Val(Trim(tboxDRatio.Text))
            Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 33) & DRatio, ListBox1)
        Catch ex As Exception
            ShowErr(ex)
        End Try
    End Sub

    Private Sub btnNetMode_Click(sender As Object, e As EventArgs) Handles btnNetMode.Click
        Try

            If mConnectMode <> 1 Then
                mConnectMode = 1
                Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 44), ListBox1)
                Exit Sub
            End If

            mFlag_TCP = Not mFlag_TCP
            If mFlag_TCP Then
                btnNetMode.Text = "TCP"
            Else
                btnNetMode.Text = "UDP"
            End If

        Catch ex As Exception
            ShowErr(ex)
        End Try
    End Sub

    Private Sub Form_FormClosing(ByVal sender As System.Object, ByVal e As System.Windows.Forms.FormClosingEventArgs) Handles MyBase.FormClosing
        Try
            If btnStartSrv.Text = sStrings(gStringInt, 32) Then
                mFlag_Close = True

                If mConnectMode = 0 Then
                    mBluetoothListener.Dispose()

                Else
                    mS_Listener.Dispose()
                    mS_Listener.Close()  '关闭Socket
                End If

                If Not IsNothing(ss) Then
                    ss.Disconnect(False)
                    ss.Dispose()
                    ss.Close()
                End If

                mT_Listener.Abort(1)
                'mT_Shower.Abort(1)
            End If

        Catch ex As Exception
            'Dim StackFrame As New StackFrame()
            'Dim MethodBase As MethodBase = StackFrame.GetMethod()
            'Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), MethodBase.Name & ": " & ex.Message, ListBox1)
        Finally

        End Try
    End Sub


    'Private Sub btnSetSingleX_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
    '    SingleX = Val(tboxSetSingleX.Text)
    '    If SingleX < 0 Then SingleX = 0
    'End Sub

    Private Sub btnIP_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btnIP.Click
        If mConnectMode <> 1 Then
            mConnectMode = 1
            Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 44), ListBox1)
        End If
        IPData(1).IP = tboxIP.Text
        Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 20) & IPData(1).IP, ListBox1)
    End Sub

    'Private Sub btnSetSR_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
    '    ShakeRange = Val(tboxSetSR.Text)
    '    If ShakeRange < 0 Then ShakeRange = 0
    'End Sub

    Private Sub btnTest_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btnTest.Click
        mFlag_DataChange = Not mFlag_DataChange
        'Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), sStrings(gStringInt, 21) & IIf(mFlag_DataChange = True, sStrings(gStringInt, 22), sStrings(gStringInt, 23)), ListBox1)
        btnTest.Text = sStrings(gStringInt, 21) & IIf(mFlag_DataChange = True, sStrings(gStringInt, 22), sStrings(gStringInt, 23))

    End Sub


    Private Sub FfbFunction1(ByVal data As System.IntPtr, ByVal userData As Object)

        Try


            Dim tmpstr As String

            'Dim Condition As FFB_EFF_COND
            'If vJoy.Ffb_h_Eff_Cond(data, Condition) = 0 Then

            '    'If (Condition.isY) Then
            '    '    tmpstr = "Y Axis"
            '    'Else
            '    '    tmpstr = "X Axis"
            '    tmpstr = CStr(Val(Condition.CenterPointOffset) * 10000 / 127)
            '    Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), tmpstr, lblCPO)

            '    tmpstr = CStr(Val(Condition.PosCoeff) * 10000 / 127)
            '    Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), tmpstr, lblPC)

            '    tmpstr = CStr(Val(Condition.NegCoeff) * 10000 / 127)
            '    Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), tmpstr, lblNC)

            '    tmpstr = CStr(Val(Condition.PosSatur) * 10000 / 255)
            '    Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), tmpstr, lblPS)

            '    tmpstr = CStr(Val(Condition.NegSatur) * 10000 / 255)
            '    Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), tmpstr, lblNS)

            '    tmpstr = CStr(Val(Condition.DeadBand) * 10000 / 255)
            '    Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), tmpstr, lblDB)

            'End If


            Dim Constant As FFB_EFF_CONSTANT


            If mFlag_FFB Then
                If vJoy.Ffb_h_Eff_Constant(data, Constant) = 0 Then

                    tmpstr = CStr(Constant.EffectBlockIndex)
                    mFFBData = Val(Constant.Magnitude)
                    If mFlag_DataChange Then
                        Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), tmpstr, lblEBI)
                        Me.Invoke(New wt_chaozuoTBox(AddressOf Main_ShowinTextBox), CStr(mFFBData), lblMG)
                    End If

                End If
            End If



        Catch ex As Exception
            '    Dim StackFrame As New StackFrame()
            '    Dim MethodBase As MethodBase = StackFrame.GetMethod()
            '    Me.Invoke(New wt_chaozuoLBox(AddressOf Main_ShowinListBox), MethodBase.Name & ": " & ex.Message, ListBox1)
        End Try
    End Sub


    Private Sub btn_FFB_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_FFB.Click
        Try
            mFlag_FFB = Not mFlag_FFB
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

