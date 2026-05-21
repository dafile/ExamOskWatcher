net use "\\10.10.103.26\C$" /user:hzzx "1"
Copy-Item "C:\Users\IT\FloatingKeyboard\ExamOskWatcher.exe" "\\10.10.103.26\C$\Users\hzzx\Desktop\ExamOskWatcher.exe" -Force
net use "\\10.10.103.26\C$" /delete /y
Write-Host "Done"
