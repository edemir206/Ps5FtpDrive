Option Explicit
' Usado pelo atalho da pasta Iniciar: monta o PS5 em segundo plano,
' sem janela e sem mensagens (se o PS5 estiver desligado, apenas ignora).

Dim sh, fso, base
Set sh = CreateObject("WScript.Shell")
Set fso = CreateObject("Scripting.FileSystemObject")
base = fso.GetParentFolderName(WScript.ScriptFullName)

sh.Run "cmd /c """ & base & "\montar-ps5.cmd"" /auto", 0, False
