Option Explicit
' Monta a raiz do PS5 na unidade configurada e abre o Explorer.
' Mostra uma mensagem amigavel se o PS5 nao estiver acessivel.

Dim sh, fso, base, drive, f, line, p, i
Set sh = CreateObject("WScript.Shell")
Set fso = CreateObject("Scripting.FileSystemObject")
base = fso.GetParentFolderName(WScript.ScriptFullName)
drive = "P:"

If fso.FileExists(base & "\config.ini") Then
  Set f = fso.OpenTextFile(base & "\config.ini", 1)
  Do While Not f.AtEndOfStream
    line = Trim(f.ReadLine)
    If InStr(line, "=") > 0 And Left(line, 1) <> ";" Then
      p = Split(line, "=", 2)
      If LCase(Trim(p(0))) = "drive" Then drive = Trim(p(1))
    End If
  Loop
  f.Close
End If

sh.Run "cmd /c """ & base & "\montar-ps5.cmd"" /auto", 0, False

For i = 1 To 40
  If fso.FolderExists(drive & "\") Then Exit For
  WScript.Sleep 500
Next

If fso.FolderExists(drive & "\") Then
  sh.Run "explorer.exe " & drive & "\", 1, False
Else
  MsgBox "Nao foi possivel montar " & drive & "." & vbCrLf & vbCrLf & _
         "1) O PS5 esta ligado e com o ftpsrv.elf rodando?" & vbCrLf & _
         "2) O IP em config.ini esta correto?" & vbCrLf & _
         "3) Ja rodou instalar.cmd nesta maquina?" & vbCrLf & vbCrLf & _
         "Detalhes em: " & base & "\logs", 16, "Ps5FtpDrive"
End If
