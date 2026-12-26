Imports System
Imports System.IO
Imports System.Net
Imports System.Net.Sockets
Imports System.Net.Security
Imports System.Security.Authentication
Imports System.Security.Cryptography
Imports System.Security.Cryptography.X509Certificates
Imports System.Text
Imports System.Threading
Imports System.Text.RegularExpressions

' Only the LAN exchange uses this listener. No files, redirects, proxying or control frames.
Public NotInheritable Class LanPairing
    Implements IDisposable
    Private Const Origin As String = "https://wangcanhao-cmd.github.io"
    Private ReadOnly gate As New Object()
    Private ReadOnly slots As New SemaphoreSlim(6)
    Private ReadOnly folder As String
    Private ReadOnly listener As TcpListener
    Private ReadOnly received As Action(Of String)
    Private ReadOnly tls As X509Certificate2
    Private ReadOnly rootBytes As Byte()
    Private secret As Byte()
    Private offer As String = ""
    Private ticket As String = ""
    Private expires As DateTime
    Private closed As Boolean
    Public ReadOnly Address As String

    Private Shared Function RandomBytes(count As Integer) As Byte()
        Dim result(count - 1) As Byte
        Using gen As RandomNumberGenerator = RandomNumberGenerator.Create()
            gen.GetBytes(result)
        End Using
        Return result
    End Function

    Private Shared Function HexText(data As Byte()) As String
        Return BitConverter.ToString(data).Replace("-", "").ToLowerInvariant()
    End Function

    Public Shared Function PrivateV4(ip As IPAddress) As Boolean
        If ip.AddressFamily <> AddressFamily.InterNetwork Then Return False
        Dim a = ip.GetAddressBytes()
        Return a(0) = 10 OrElse (a(0) = 172 AndAlso a(1) >= 16 AndAlso a(1) <= 31) OrElse (a(0) = 192 AndAlso a(1) = 168)
    End Function

    Private Sub SaveLocal(name As String, data As Byte())
        Dim dest = Path.Combine(folder, name)
        Dim tmp = dest & ".new"
        File.WriteAllBytes(tmp, ProtectedData.Protect(data, Nothing, DataProtectionScope.CurrentUser))
        If File.Exists(dest) Then
            File.Replace(tmp, dest, Nothing)
        Else
            File.Move(tmp, dest)
        End If
    End Sub

    Private Function LoadLocal(name As String) As Byte()
        Dim dest = Path.Combine(folder, name)
        If Not File.Exists(dest) Then Return Nothing
        Return ProtectedData.Unprotect(File.ReadAllBytes(dest), Nothing, DataProtectionScope.CurrentUser)
    End Function

    Public Sub New(ip As IPAddress, callback As Action(Of String))
        If Not PrivateV4(ip) Then Throw New ArgumentException("请选择电脑的局域网 IPv4 地址")
        Address = ip.ToString()
        received = callback
        folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WheelSimu", "Pairing")
        Directory.CreateDirectory(folder)
        secret = LoadLocal("pair.key")
        If secret Is Nothing Then Rotate()
        Dim fileId = Address & ".dat"
        Dim bundle = LoadLocal(fileId)
        If bundle IsNot Nothing Then
            Using ms As New MemoryStream(bundle), br As New BinaryReader(ms)
                rootBytes = br.ReadBytes(br.ReadInt32())
                tls = New X509Certificate2(br.ReadBytes(br.ReadInt32()), "", X509KeyStorageFlags.UserKeySet)
            End Using
            If tls.NotAfter.ToUniversalTime() < DateTime.UtcNow.AddDays(1) Then
                tls.Dispose()
                tls = Nothing
            End If
        End If
        If tls Is Nothing Then
            ' The one-use issuer key is ephemeral and is never exported.
            Dim now = DateTimeOffset.UtcNow.AddMinutes(-10)
            Using signer As New RSACng(2048), leafKey As New RSACng(2048)
                Dim issuer As New CertificateRequest("CN=WheelSimu " & Address & " " & HexText(RandomBytes(4)), signer, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
                issuer.CertificateExtensions.Add(New X509BasicConstraintsExtension(True, True, 0, True))
                issuer.CertificateExtensions.Add(New X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign Or X509KeyUsageFlags.CrlSign, True))
                issuer.CertificateExtensions.Add(New X509SubjectKeyIdentifierExtension(issuer.PublicKey, False))
                Using ca = issuer.CreateSelfSigned(now, now.AddDays(200))
                    rootBytes = ca.Export(X509ContentType.Cert)
                    Dim leaf As New CertificateRequest("CN=" & Address, leafKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
                    Dim san As New SubjectAlternativeNameBuilder()
                    san.AddIpAddress(ip)
                    leaf.CertificateExtensions.Add(san.Build())
                    leaf.CertificateExtensions.Add(New X509BasicConstraintsExtension(False, False, 0, True))
                    leaf.CertificateExtensions.Add(New X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature Or X509KeyUsageFlags.KeyEncipherment, True))
                    Dim usages As New OidCollection()
                    usages.Add(New Oid("1.3.6.1.5.5.7.3.1"))
                    leaf.CertificateExtensions.Add(New X509EnhancedKeyUsageExtension(usages, False))
                    Using pub = leaf.Create(ca, now, now.AddDays(190), RandomBytes(16)), full = pub.CopyWithPrivateKey(leafKey)
                        Dim pfx = full.Export(X509ContentType.Pfx, "")
                        Using ms As New MemoryStream(), bw As New BinaryWriter(ms)
                            bw.Write(rootBytes.Length)
                            bw.Write(rootBytes)
                            bw.Write(pfx.Length)
                            bw.Write(pfx)
                            SaveLocal(fileId, ms.ToArray())
                        End Using
                        tls = New X509Certificate2(pfx, "", X509KeyStorageFlags.UserKeySet)
                    End Using
                End Using
            End Using
        End If
        listener = New TcpListener(ip, 5053)
        listener.Start(8)
        Dim worker As New Thread(AddressOf AcceptLoop) With {.IsBackground = True}
        worker.Start()
    End Sub

    Public Function CertificateInfo() As String
        Using sha = SHA256.Create()
            Return tls.NotAfter.ToString("yyyy-MM-dd") & "|" & HexText(sha.ComputeHash(rootBytes))
        End Using
    End Function

    Public Sub ExportCertificate(dest As String)
        File.WriteAllBytes(dest, rootBytes)
    End Sub

    Public Function PairCode() As String
        SyncLock gate
            Return "WHEEL2|" & Address & "|" & HexText(secret) & "|" & Convert.ToBase64String(rootBytes)
        End SyncLock
    End Function

    Public Sub Rotate()
        SyncLock gate
            Dim value = RandomBytes(32)
            SaveLocal("pair.key", value)
            secret = value
            ticket = ""
        End SyncLock
    End Sub

    Public Sub Publish(value As String)
        SyncLock gate
            offer = value
            ticket = ""
        End SyncLock
    End Sub

    Private Sub AcceptLoop()
        Do
            Try
                Dim c = listener.AcceptTcpClient()
                If Not slots.Wait(0) Then
                    c.Close()
                Else
                    ThreadPool.QueueUserWorkItem(AddressOf Serve, c)
                End If
            Catch ex As Exception
                Return
            End Try
        Loop
    End Sub

    Private Function Valid(message As String, tag As String) As Boolean
        If tag.Length <> 64 Then Return False
        Using mac As New HMACSHA256(secret)
            Dim expected = HexText(mac.ComputeHash(Encoding.ASCII.GetBytes(message)))
            Dim diff As Integer = 0
            For i As Integer = 0 To 63
                diff = diff Or (AscW(expected(i)) Xor AscW(tag(i)))
            Next
            Return diff = 0
        End Using
    End Function

    Private Function Exchange(body As String) As String
        Dim fields = body.Split("|"c)
        SyncLock gate
            If closed Then Return "busy"
            If fields.Length = 3 AndAlso fields(0) = "get" AndAlso Regex.IsMatch(fields(1), "\A[a-f0-9]{32}\z") AndAlso Valid("get|" & fields(1), fields(2)) Then
                If offer = "" Then Return "busy"
                ticket = HexText(RandomBytes(16))
                expires = DateTime.UtcNow.AddSeconds(45)
                Return ticket & "|" & offer
            End If
            If fields.Length = 4 AndAlso fields(0) = "put" AndAlso ticket <> "" AndAlso fields(1) = ticket AndAlso DateTime.UtcNow < expires AndAlso Regex.IsMatch(fields(2), "\AWS2\.[A-Za-z0-9+/=]+\z") AndAlso Valid("put|" & ticket & "|" & fields(2), fields(3)) Then
                ticket = ""
                offer = ""
                received(fields(2))
                Return "ok"
            End If
            Return "invalid"
        End SyncLock
    End Function

    Private Sub Serve(state As Object)
        Using c = DirectCast(state, TcpClient)
            Try
                Using deadline As New System.Threading.Timer(Sub(unused) c.Close(), Nothing, 12000, Timeout.Infinite), stream As New SslStream(c.GetStream(), False)
                    stream.AuthenticateAsServer(tls, False, SslProtocols.Tls12, False)
                    Dim hdr As New StringBuilder()
                    While hdr.Length < 12288
                        Dim n = stream.ReadByte()
                        If n < 0 OrElse n > 127 Then Return
                        hdr.Append(ChrW(n))
                        If n = 10 AndAlso hdr.Length >= 4 AndAlso hdr.ToString(hdr.Length - 4, 4) = vbCrLf & vbCrLf Then Exit While
                    End While
                    Dim headers = hdr.ToString()
                    If Not headers.EndsWith(vbCrLf & vbCrLf) OrElse Not Regex.IsMatch(headers, "(?im)^Host: *" & Regex.Escape(Address) & ":5053\r$") Then Return
                    Dim reply As String = ""
                    If headers.StartsWith("GET /health HTTP/1.1" & vbCrLf) Then
                        reply = "WheelSimu HTTPS 5053 OK"
                    ElseIf Not Regex.IsMatch(headers, "(?im)^Origin: *" & Regex.Escape(Origin) & "\r$") Then
                        Return
                    ElseIf headers.StartsWith("POST /pair HTTP/1.1" & vbCrLf) Then
                        Dim matches = Regex.Matches(headers, "(?im)^Content-Length: *([0-9]{1,5})\r$")
                        If matches.Count <> 1 OrElse Regex.IsMatch(headers, "(?im)^Transfer-Encoding:") Then Return
                        Dim count = Integer.Parse(matches(0).Groups(1).Value)
                        If count < 1 OrElse count > 65000 Then Return
                        Dim payload(count - 1) As Byte
                        Dim offset As Integer = 0
                        While offset < count
                            Dim got = stream.Read(payload, offset, count - offset)
                            If got <= 0 Then Return
                            offset += got
                        End While
                        reply = Exchange(Encoding.ASCII.GetString(payload))
                    ElseIf Not headers.StartsWith("OPTIONS /pair HTTP/1.1" & vbCrLf) Then
                        Return
                    End If
                    Dim response = "HTTP/1.1 200 OK" & vbCrLf & "Access-Control-Allow-Origin: " & Origin & vbCrLf & "Access-Control-Allow-Methods: GET, POST, OPTIONS" & vbCrLf & "Access-Control-Allow-Headers: Content-Type" & vbCrLf & "Access-Control-Allow-Private-Network: true" & vbCrLf & "Content-Type: text/plain" & vbCrLf & "Cache-Control: no-store" & vbCrLf & "Connection: close" & vbCrLf & "Content-Length: " & reply.Length & vbCrLf & vbCrLf & reply
                    Dim data = Encoding.ASCII.GetBytes(response)
                    stream.Write(data, 0, data.Length)
                End Using
            Catch ex As Exception
                ' Reject malformed, interrupted or timed-out exchanges without stopping the listener.
            Finally
                slots.Release()
            End Try
        End Using
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        SyncLock gate
            closed = True
            ticket = ""
            offer = ""
        End SyncLock
        listener.Stop()
        tls.Dispose()
    End Sub
End Class
