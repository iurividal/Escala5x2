@echo off
title EscalaLab - Laboratorio de Escalas
setlocal enabledelayedexpansion

:: 1. Verificar se o processo EscalaLab.exe ja esta rodando
tasklist /FI "IMAGENAME eq EscalaLab.exe" 2>nul | findstr /I "EscalaLab.exe" >nul
if not errorlevel 1 (
    echo ========================================================
    echo   [INFO] O EscalaLab ja esta ativo no sistema!
    echo ========================================================
    echo.
    echo Abrindo o painel no seu navegador...
    start "" http://localhost:5000
    exit /b 0
)

:: 2. Se nao existir o atalho com icone, cria automaticamente
if not exist "%~dp0EscalaLab.lnk" (
    echo Set W = CreateObject("WScript.Shell") > "%temp%\mkelink.vbs"
    echo Set S = W.CreateShortcut("%~dp0EscalaLab.lnk") >> "%temp%\mkelink.vbs"
    echo S.TargetPath = "%~dp0INICIAR_ESCALALAB.bat" >> "%temp%\mkelink.vbs"
    echo S.WorkingDirectory = "%~dp0" >> "%temp%\mkelink.vbs"
    echo S.IconLocation = "%~dp0icon.ico,0" >> "%temp%\mkelink.vbs"
    echo S.Description = "EscalaLab - Sistema Portatil de Gestao de Escalas" >> "%temp%\mkelink.vbs"
    echo S.Save >> "%temp%\mkelink.vbs"
    cscript //nologo "%temp%\mkelink.vbs" >nul 2>&1
    del "%temp%\mkelink.vbs" >nul 2>&1
)

:: 3. Iniciar o servidor local e abrir o navegador
echo ========================================================
echo   EscalaLab - Sistema Portatil de Gestao de Escalas
echo ========================================================
echo.
echo Iniciando o servidor local e abrindo o navegador...
echo Para encerrar, basta fechar esta janela.
echo.
start "" "%~dp0EscalaLab.exe"
