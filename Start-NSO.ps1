param([switch]$ServerOnly)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$l=Join-Path $PSScriptRoot 'localrun'
function FindLocalListener($port){
 [Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners() | Where-Object {$_.Port -eq $port -and $_.Address.ToString() -eq '127.0.0.1'}
}
function WaitLocalPort($port){
 for($i=0;$i -lt 60;$i++){if(FindLocalListener $port){return};Start-Sleep -Milliseconds 500}
 throw "Port $port unavailable. Check localrun logs."
}
$my='C:\Program Files\MySQL\MySQL Server 8.0\bin'
if(!(FindLocalListener 33326)){
 Start-Process "$my\mysqld.exe" -WindowStyle Hidden -ArgumentList "--no-defaults --datadir=`"$l\mysql`" --bind-address=127.0.0.1 --port=33326 --mysqlx=OFF --secure-file-priv=NULL --console" -RedirectStandardError "$l\mysql-start.log"
 WaitLocalPort 33326
}
$dir=& "$my\mysql.exe" "--defaults-file=$l\root.ini" -N -B --raw -e "select @@datadir"
if(!$dir -or ([IO.Path]::GetFullPath($dir).TrimEnd('\') -ne "$l\mysql")){throw 'Incorrect MySQL instance'}
if(!(FindLocalListener 14444)){
 Start-Process 'C:\Program Files\Java\jdk-21\bin\java.exe' -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -ArgumentList '-Dnso.local=true -Xmx1800m -Dfile.encoding=UTF-8 -cp "localrun/classes;src/main/resources;SRC_NSOZVIP.jar" com.tea.server.NinjaSchool' -RedirectStandardOutput "$l\java-start.log" -RedirectStandardError "$l\java-errors.log"
 WaitLocalPort 14444
}
if($ServerOnly){return}
$exe="$l\Player\ForestAdventure.exe"
if(!(Get-Process -Name ForestAdventure -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq $exe})){
 $p=Start-Process $exe -WorkingDirectory "$l\Player" -ArgumentList "-force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile `"$l\visible.log`"" -PassThru
 $p.Id|Set-Content "$l\play.pid"
}
