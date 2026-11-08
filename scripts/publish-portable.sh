#!/usr/bin/env bash
set -e

DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$DIR"

echo "==================================================="
echo "Publicando Escala 5x2 - Binario Unico Portatil win-x64"
echo "==================================================="

dotnet publish src/Escala5x2.App/Escala5x2.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist/Escala5x2

echo ""
echo "==================================================="
echo "Publicacao concluida com sucesso em dist/Escala5x2/"
echo "Executavel gerado: dist/Escala5x2/Escala5x2.App.exe"
echo "==================================================="
