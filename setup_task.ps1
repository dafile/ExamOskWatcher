$pwd = ConvertTo-SecureString '1' -AsPlainText -Force
$cred = New-Object PSCredential('hzzx', $pwd)

# Copy watcher to a permanent location
net use "\\10.10.103.26\C$" /user:hzzx "1"
Copy-Item "C:\Users\IT\FloatingKeyboard\ExamOskWatcher.exe" "\\10.10.103.26\C$\Users\hzzx\AppData\Local\ExamOskWatcher.exe" -Force
net use "\\10.10.103.26\C$" /delete /y

# Create scheduled task on remote machine via WMI
$remoteScript = @'
$taskName = "ExamOskWatcher"
$exePath = "C:\Users\hzzx\AppData\Local\ExamOskWatcher.exe"

# Remove old task if exists
schtasks /delete /tn $taskName /f 2>$null

# Create task: run at user logon, hidden
schtasks /create /tn $taskName /tr $exePath /sc ONLOGON /rl HIGHEST /f

# Start it now
Start-Process $exePath -WindowStyle Hidden
'@

# Execute remote script via WMI - run cmd to execute schtasks and start the watcher
Invoke-WmiMethod -ComputerName 10.10.103.26 -Credential $cred -Class Win32_Process -Name Create -ArgumentList 'cmd /c schtasks /create /tn "ExamOskWatcher" /tr "C:\Users\hzzx\AppData\Local\ExamOskWatcher.exe" /sc ONLOGON /rl HIGHEST /f'

Start-Sleep -Seconds 2

# Kill old watcher in session 0
$old = Get-WmiObject Win32_Process -ComputerName 10.10.103.26 -Credential $cred -Filter "Name='ExamOskWatcher.exe'"
foreach ($p in $old) { $p.Terminate() }

Start-Sleep -Seconds 1

# Start new watcher in user session via schtasks /run
Invoke-WmiMethod -ComputerName 10.10.103.26 -Credential $cred -Class Win32_Process -Name Create -ArgumentList 'cmd /c schtasks /run /tn "ExamOskWatcher"'

Write-Host "Setup complete"
