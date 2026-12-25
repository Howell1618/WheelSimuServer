$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path 'WheelSimuServer/WheelSimuServer/bin/ci/WheelSimu Server.exe').Path)
$ip=[Net.Dns]::GetHostAddresses([Net.Dns]::GetHostName()) | Where-Object {[WheelSimuServer.LanPairing]::PrivateV4($_)} | Select-Object -First 1
if(!$ip){throw "No LAN"}
$client=[WheelSimuServer.LanPairing]::new($ip,$null)
$qr=$client.PairCode()
$cert=$client.CertificateInfo()
$client.Dispose()
$client=[WheelSimuServer.LanPairing]::new($ip,$null)
if ($qr -ne $client.PairCode() -or $cert -ne $client.CertificateInfo()){throw "persistence"}
$client.ExportCertificate("$PWD\test.cer")
$client.Publish('WS1.test')
$key=$qr.Split('|')[2]
$bytes=[byte[]]@(for($i=0;$i -lt 64;$i+=2){[Convert]::ToByte($key.Substring($i,2),16)})
$mac=[Security.Cryptography.HMACSHA256]::new($bytes)
$msg='get|01234567890123456789012345678901'
$tag=[BitConverter]::ToString($mac.ComputeHash([Text.Encoding]::ASCII.GetBytes($msg))).Replace('-','').ToLower()
function Test-Pair {
  $result= & curl.exe --noproxy "*" -fsS --max-time 10 --cacert test.cer -H 'Origin: https://wangcanhao-cmd.github.io' --data "$msg|$tag" "https://$($ip):5053/pair"
  if($LASTEXITCODE){throw "TLS request failed"}
  return $result
}
if((Test-Pair) -notlike '*|WS1.test'){throw "offer"}
$client.Rotate()
if((Test-Pair) -ne 'invalid'){throw "rotate"}
$client.Dispose()
Write-Host "LAN certificate, persistent binding, HMAC and revocation passed"
