<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmSrv
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmSrv))
        Me.btnStartSrv = New System.Windows.Forms.Button()
        Me.ListBox1 = New System.Windows.Forms.ListBox()
        Me.lblSteering = New System.Windows.Forms.Label()
        Me.lblVersionNo = New System.Windows.Forms.Label()
        Me.btnIP = New System.Windows.Forms.Button()
        Me.tboxIP = New System.Windows.Forms.TextBox()
        Me.lblCntState = New System.Windows.Forms.Label()
        Me.btnTest = New System.Windows.Forms.Button()
        Me.btn_FFB = New System.Windows.Forms.Button()
        Me.lblMG = New System.Windows.Forms.Label()
        Me.Label16 = New System.Windows.Forms.Label()
        Me.Label17 = New System.Windows.Forms.Label()
        Me.lblEBI = New System.Windows.Forms.Label()
        Me.tboxDRatio = New System.Windows.Forms.TextBox()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.Label2 = New System.Windows.Forms.Label()
        Me.btnDRatio = New System.Windows.Forms.Button()
        Me.optUDP = New System.Windows.Forms.RadioButton()
        Me.optTCP = New System.Windows.Forms.RadioButton()
        Me.optWebRTC = New System.Windows.Forms.RadioButton()
        Me.lblNetMode = New System.Windows.Forms.Label()
        Me.gboxNetwork = New System.Windows.Forms.GroupBox()
        Me.tacLinkMethod = New System.Windows.Forms.TabControl()
        Me.TabPage1 = New System.Windows.Forms.TabPage()
        Me.btnBluetooth = New System.Windows.Forms.Button()
        Me.TabPage2 = New System.Windows.Forms.TabPage()
        Me.gboxGame = New System.Windows.Forms.GroupBox()
        Me.gboxData = New System.Windows.Forms.GroupBox()
        Me.lblSwitchTestMode = New System.Windows.Forms.Label()
        Me.gboxNetwork.SuspendLayout()
        Me.tacLinkMethod.SuspendLayout()
        Me.TabPage1.SuspendLayout()
        Me.TabPage2.SuspendLayout()
        Me.gboxGame.SuspendLayout()
        Me.gboxData.SuspendLayout()
        Me.SuspendLayout()
        '
        'btnStartSrv
        '
        Me.btnStartSrv.Location = New System.Drawing.Point(6, 20)
        Me.btnStartSrv.Name = "btnStartSrv"
        Me.btnStartSrv.Size = New System.Drawing.Size(207, 37)
        Me.btnStartSrv.TabIndex = 1
        Me.btnStartSrv.Text = "START"
        Me.btnStartSrv.UseVisualStyleBackColor = True
        '
        'ListBox1
        '
        Me.ListBox1.FormattingEnabled = True
        Me.ListBox1.HorizontalScrollbar = True
        Me.ListBox1.ItemHeight = 12
        Me.ListBox1.Location = New System.Drawing.Point(12, 12)
        Me.ListBox1.Name = "ListBox1"
        Me.ListBox1.ScrollAlwaysVisible = True
        Me.ListBox1.Size = New System.Drawing.Size(401, 148)
        Me.ListBox1.TabIndex = 8
        '
        'lblSteering
        '
        Me.lblSteering.AutoSize = True
        Me.lblSteering.Location = New System.Drawing.Point(111, 25)
        Me.lblSteering.Name = "lblSteering"
        Me.lblSteering.Size = New System.Drawing.Size(11, 12)
        Me.lblSteering.TabIndex = 22
        Me.lblSteering.Text = "0"
        '
        'lblVersionNo
        '
        Me.lblVersionNo.AutoSize = True
        Me.lblVersionNo.Location = New System.Drawing.Point(309, 398)
        Me.lblVersionNo.Name = "lblVersionNo"
        Me.lblVersionNo.Size = New System.Drawing.Size(59, 12)
        Me.lblVersionNo.TabIndex = 32
        Me.lblVersionNo.Text = "VersionNo"
        '
        'btnIP
        '
        Me.btnIP.Location = New System.Drawing.Point(113, 36)
        Me.btnIP.Name = "btnIP"
        Me.btnIP.Size = New System.Drawing.Size(94, 21)
        Me.btnIP.TabIndex = 43
        Me.btnIP.Text = "SET Server IP"
        Me.btnIP.UseVisualStyleBackColor = True
        '
        'tboxIP
        '
        Me.tboxIP.Location = New System.Drawing.Point(8, 36)
        Me.tboxIP.Name = "tboxIP"
        Me.tboxIP.Size = New System.Drawing.Size(99, 21)
        Me.tboxIP.TabIndex = 44
        Me.tboxIP.Text = "192.168.101.101"
        Me.tboxIP.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        '
        'lblCntState
        '
        Me.lblCntState.AutoSize = True
        Me.lblCntState.Location = New System.Drawing.Point(152, 0)
        Me.lblCntState.Name = "lblCntState"
        Me.lblCntState.Size = New System.Drawing.Size(65, 12)
        Me.lblCntState.TabIndex = 48
        Me.lblCntState.Text = "Disconnect"
        '
        'btnTest
        '
        Me.btnTest.Location = New System.Drawing.Point(11, 155)
        Me.btnTest.Name = "btnTest"
        Me.btnTest.Size = New System.Drawing.Size(116, 33)
        Me.btnTest.TabIndex = 49
        Me.btnTest.Text = "SWITCH TEST MODE"
        Me.btnTest.UseVisualStyleBackColor = True
        '
        'btn_FFB
        '
        Me.btn_FFB.Location = New System.Drawing.Point(6, 43)
        Me.btn_FFB.Name = "btn_FFB"
        Me.btn_FFB.Size = New System.Drawing.Size(207, 23)
        Me.btn_FFB.TabIndex = 51
        Me.btn_FFB.Text = "Close FFB"
        Me.btn_FFB.UseVisualStyleBackColor = True
        '
        'lblMG
        '
        Me.lblMG.AutoSize = True
        Me.lblMG.Location = New System.Drawing.Point(111, 67)
        Me.lblMG.Name = "lblMG"
        Me.lblMG.Size = New System.Drawing.Size(11, 12)
        Me.lblMG.TabIndex = 66
        Me.lblMG.Text = "0"
        '
        'Label16
        '
        Me.Label16.AutoSize = True
        Me.Label16.Location = New System.Drawing.Point(9, 67)
        Me.Label16.Name = "Label16"
        Me.Label16.Size = New System.Drawing.Size(65, 12)
        Me.Label16.TabIndex = 65
        Me.Label16.Text = "Magnitude:"
        '
        'Label17
        '
        Me.Label17.AutoSize = True
        Me.Label17.Location = New System.Drawing.Point(9, 46)
        Me.Label17.Name = "Label17"
        Me.Label17.Size = New System.Drawing.Size(77, 12)
        Me.Label17.TabIndex = 64
        Me.Label17.Text = "EffectBlock:"
        '
        'lblEBI
        '
        Me.lblEBI.AutoSize = True
        Me.lblEBI.Location = New System.Drawing.Point(111, 46)
        Me.lblEBI.Name = "lblEBI"
        Me.lblEBI.Size = New System.Drawing.Size(11, 12)
        Me.lblEBI.TabIndex = 63
        Me.lblEBI.Text = "0"
        '
        'tboxDRatio
        '
        Me.tboxDRatio.Location = New System.Drawing.Point(63, 16)
        Me.tboxDRatio.Name = "tboxDRatio"
        Me.tboxDRatio.Size = New System.Drawing.Size(44, 21)
        Me.tboxDRatio.TabIndex = 67
        Me.tboxDRatio.Text = "1.0"
        Me.tboxDRatio.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Location = New System.Drawing.Point(9, 25)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(65, 12)
        Me.Label1.TabIndex = 68
        Me.Label1.Text = "Direction:"
        '
        'Label2
        '
        Me.Label2.AutoSize = True
        Me.Label2.Location = New System.Drawing.Point(6, 20)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(53, 12)
        Me.Label2.TabIndex = 69
        Me.Label2.Text = "D Ratio:"
        '
        'btnDRatio
        '
        Me.btnDRatio.Font = New System.Drawing.Font("SimSun", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(134, Byte))
        Me.btnDRatio.Location = New System.Drawing.Point(113, 16)
        Me.btnDRatio.Name = "btnDRatio"
        Me.btnDRatio.Size = New System.Drawing.Size(100, 21)
        Me.btnDRatio.TabIndex = 70
        Me.btnDRatio.Text = "SET"
        Me.btnDRatio.UseVisualStyleBackColor = True
        '
        Me.optUDP.Appearance = System.Windows.Forms.Appearance.Button
        Me.optUDP.Location = New System.Drawing.Point(6, 2)
        Me.optUDP.Name = "optUDP"
        Me.optUDP.Size = New System.Drawing.Size(60, 28)
        Me.optUDP.TabIndex = 70
        Me.optUDP.Text = "UDP"
        Me.optUDP.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        Me.optUDP.UseVisualStyleBackColor = True
        Me.optTCP.Appearance = System.Windows.Forms.Appearance.Button
        Me.optTCP.Location = New System.Drawing.Point(69, 2)
        Me.optTCP.Name = "optTCP"
        Me.optTCP.Size = New System.Drawing.Size(60, 28)
        Me.optTCP.TabIndex = 71
        Me.optTCP.Text = "TCP"
        Me.optTCP.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        Me.optTCP.UseVisualStyleBackColor = True
        Me.optWebRTC.Appearance = System.Windows.Forms.Appearance.Button
        Me.optWebRTC.Location = New System.Drawing.Point(132, 2)
        Me.optWebRTC.Name = "optWebRTC"
        Me.optWebRTC.Size = New System.Drawing.Size(75, 28)
        Me.optWebRTC.TabIndex = 72
        Me.optWebRTC.Text = "WebRTC"
        Me.optWebRTC.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        Me.optWebRTC.UseVisualStyleBackColor = True
        Me.lblNetMode.AutoSize = False
        Me.lblNetMode.Location = New System.Drawing.Point(5, 34)
        Me.lblNetMode.Name = "lblNetMode"
        Me.lblNetMode.Size = New System.Drawing.Size(203, 23)
        Me.lblNetMode.Visible = False
        Me.lblNetMode.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        '
        'gboxNetwork
        '
        Me.gboxNetwork.Controls.Add(Me.tacLinkMethod)
        Me.gboxNetwork.Controls.Add(Me.btnStartSrv)
        Me.gboxNetwork.Controls.Add(Me.lblCntState)
        Me.gboxNetwork.Location = New System.Drawing.Point(12, 172)
        Me.gboxNetwork.Name = "gboxNetwork"
        Me.gboxNetwork.Size = New System.Drawing.Size(229, 157)
        Me.gboxNetwork.TabIndex = 73
        Me.gboxNetwork.TabStop = False
        Me.gboxNetwork.Text = "Network Setting"
        '
        'tacLinkMethod
        '
        Me.tacLinkMethod.Controls.Add(Me.TabPage1)
        Me.tacLinkMethod.Controls.Add(Me.TabPage2)
        Me.tacLinkMethod.Location = New System.Drawing.Point(2, 63)
        Me.tacLinkMethod.Name = "tacLinkMethod"
        Me.tacLinkMethod.SelectedIndex = 0
        Me.tacLinkMethod.Size = New System.Drawing.Size(221, 86)
        Me.tacLinkMethod.TabIndex = 77
        '
        'TabPage1
        '
        Me.TabPage1.Controls.Add(Me.btnBluetooth)
        Me.TabPage1.Location = New System.Drawing.Point(4, 22)
        Me.TabPage1.Name = "TabPage1"
        Me.TabPage1.Padding = New System.Windows.Forms.Padding(3)
        Me.TabPage1.Size = New System.Drawing.Size(213, 60)
        Me.TabPage1.TabIndex = 0
        Me.TabPage1.Text = "Bluetooth"
        Me.TabPage1.UseVisualStyleBackColor = True
        '
        'btnBluetooth
        '
        Me.btnBluetooth.Location = New System.Drawing.Point(6, 6)
        Me.btnBluetooth.Name = "btnBluetooth"
        Me.btnBluetooth.Size = New System.Drawing.Size(78, 23)
        Me.btnBluetooth.TabIndex = 76
        Me.btnBluetooth.Text = "Bluetooth"
        Me.btnBluetooth.UseVisualStyleBackColor = True
        '
        'TabPage2
        '
        Me.TabPage2.Controls.Add(Me.optUDP)
        Me.TabPage2.Controls.Add(Me.optTCP)
        Me.TabPage2.Controls.Add(Me.optWebRTC)
        Me.TabPage2.Controls.Add(Me.lblNetMode)
        Me.TabPage2.Controls.Add(Me.tboxIP)
        Me.TabPage2.Controls.Add(Me.btnIP)
        Me.TabPage2.Location = New System.Drawing.Point(4, 22)
        Me.TabPage2.Name = "TabPage2"
        Me.TabPage2.Padding = New System.Windows.Forms.Padding(3)
        Me.TabPage2.Size = New System.Drawing.Size(213, 60)
        Me.TabPage2.TabIndex = 1
        Me.TabPage2.Text = "WIFI"
        Me.TabPage2.UseVisualStyleBackColor = True
        '
        'gboxGame
        '
        Me.gboxGame.Controls.Add(Me.btn_FFB)
        Me.gboxGame.Controls.Add(Me.btnDRatio)
        Me.gboxGame.Controls.Add(Me.tboxDRatio)
        Me.gboxGame.Controls.Add(Me.Label2)
        Me.gboxGame.Location = New System.Drawing.Point(12, 335)
        Me.gboxGame.Name = "gboxGame"
        Me.gboxGame.Size = New System.Drawing.Size(229, 75)
        Me.gboxGame.TabIndex = 74
        Me.gboxGame.TabStop = False
        Me.gboxGame.Text = "Game Setting"
        '
        'gboxData
        '
        Me.gboxData.Controls.Add(Me.lblSwitchTestMode)
        Me.gboxData.Controls.Add(Me.Label16)
        Me.gboxData.Controls.Add(Me.lblSteering)
        Me.gboxData.Controls.Add(Me.lblEBI)
        Me.gboxData.Controls.Add(Me.btnTest)
        Me.gboxData.Controls.Add(Me.Label1)
        Me.gboxData.Controls.Add(Me.Label17)
        Me.gboxData.Controls.Add(Me.lblMG)
        Me.gboxData.Location = New System.Drawing.Point(247, 172)
        Me.gboxData.Name = "gboxData"
        Me.gboxData.Size = New System.Drawing.Size(166, 214)
        Me.gboxData.TabIndex = 75
        Me.gboxData.TabStop = False
        Me.gboxData.Text = "Data"
        '
        'lblSwitchTestMode
        '
        Me.lblSwitchTestMode.AutoSize = True
        Me.lblSwitchTestMode.Location = New System.Drawing.Point(9, 113)
        Me.lblSwitchTestMode.Name = "lblSwitchTestMode"
        Me.lblSwitchTestMode.Size = New System.Drawing.Size(149, 36)
        Me.lblSwitchTestMode.TabIndex = 69
        Me.lblSwitchTestMode.Text = "Turn on Test Mode to " & Global.Microsoft.VisualBasic.ChrW(13) & Global.Microsoft.VisualBasic.ChrW(10) & "show data or turn of it " & Global.Microsoft.VisualBasic.ChrW(13) & Global.Microsoft.VisualBasic.ChrW(10) & "to get more performance:"
        '
        'frmSrv
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 12.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(424, 411)
        Me.Controls.Add(Me.gboxData)
        Me.Controls.Add(Me.gboxGame)
        Me.Controls.Add(Me.gboxNetwork)
        Me.Controls.Add(Me.lblVersionNo)
        Me.Controls.Add(Me.ListBox1)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.Name = "frmSrv"
        Me.Text = "WheelSimu Server"
        Me.TopMost = True
        Me.gboxNetwork.ResumeLayout(False)
        Me.gboxNetwork.PerformLayout()
        Me.tacLinkMethod.ResumeLayout(False)
        Me.TabPage1.ResumeLayout(False)
        Me.TabPage2.ResumeLayout(False)
        Me.TabPage2.PerformLayout()
        Me.gboxGame.ResumeLayout(False)
        Me.gboxGame.PerformLayout()
        Me.gboxData.ResumeLayout(False)
        Me.gboxData.PerformLayout()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub
    Friend WithEvents btnStartSrv As System.Windows.Forms.Button
    Friend WithEvents ListBox1 As System.Windows.Forms.ListBox
    Friend WithEvents lblSteering As System.Windows.Forms.Label
    Friend WithEvents lblVersionNo As System.Windows.Forms.Label
    Friend WithEvents btnIP As System.Windows.Forms.Button
    Friend WithEvents tboxIP As System.Windows.Forms.TextBox
    Friend WithEvents lblCntState As System.Windows.Forms.Label
    Friend WithEvents btnTest As System.Windows.Forms.Button
    Friend WithEvents btn_FFB As System.Windows.Forms.Button
    Friend WithEvents lblMG As System.Windows.Forms.Label
    Friend WithEvents Label16 As System.Windows.Forms.Label
    Friend WithEvents Label17 As System.Windows.Forms.Label
    Friend WithEvents lblEBI As System.Windows.Forms.Label
    Friend WithEvents tboxDRatio As TextBox
    Friend WithEvents Label1 As Label
    Friend WithEvents Label2 As Label
    Friend WithEvents btnDRatio As Button
    Friend WithEvents optUDP As RadioButton
    Friend WithEvents optTCP As RadioButton
    Friend WithEvents optWebRTC As RadioButton
    Friend WithEvents lblNetMode As Label
    Friend WithEvents gboxNetwork As GroupBox
    Friend WithEvents gboxGame As GroupBox
    Friend WithEvents gboxData As GroupBox
    Friend WithEvents lblSwitchTestMode As Label
    Friend WithEvents btnBluetooth As Button
    Friend WithEvents tacLinkMethod As TabControl
    Friend WithEvents TabPage1 As TabPage
    Friend WithEvents TabPage2 As TabPage
End Class
