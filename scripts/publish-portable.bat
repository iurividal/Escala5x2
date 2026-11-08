@echo off
setlocal
cd /d "%~dp0\.."

echo ===================================================
echo Publicando Escala 5x2 - Binario Unico Portatil win-x64
echo ===================================================

dotnet publish src/Escala5x2.App/Escala5x2.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist/Escala5x2

if %ERRORLEVEL% NEQ 0 (
    echo [ERRO] Falha na publicacao do projeto.
    exit /b %ERRORLEVEL%
)

echo.
echo ===================================================
echo Publicacao concluida com sucesso em dist/Escala5x2/
echo Executavel gerado: dist/Escala5x2/Escala5x2.App.exe
echo ===================================================
endlocal
