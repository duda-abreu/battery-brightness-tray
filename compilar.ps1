# Gera artefatos\Instalar-Bateria-e-Brilho.exe.
# Precisa do .NET SDK 8 e do Visual Studio Build Tools com C++.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Invoke-Etapa([string]$Nome, [scriptblock]$Comando) {
    Write-Host $Nome
    & $Comando
    if ($LASTEXITCODE) { throw "Falhou: $Nome" }
}

$app = "$PSScriptRoot\artefatos\app"
if (Test-Path artefatos) { Remove-Item artefatos -Recurse -Force }

Invoke-Etapa 'Leitor' { & "$PSScriptRoot\src\Leitor\compilar.cmd" $app }
Invoke-Etapa 'Testes' { dotnet test testes -c Release --nologo -v q }
Invoke-Etapa 'Bateria' { dotnet build src\Bateria -c Release -o $app --nologo -v q }
Invoke-Etapa 'Brilho' { dotnet build src\Brilho -c Release -o $app --nologo -v q }

Copy-Item LICENSE $app
Compress-Archive "$app\*" artefatos\pacote.zip
Invoke-Etapa 'Instalador' { dotnet build src\Instalador -c Release -o artefatos\instalador --nologo -v q }
Move-Item artefatos\instalador\Instalar-Bateria-e-Brilho.exe artefatos
Get-Item artefatos\Instalar-Bateria-e-Brilho.exe | Select-Object Name, Length
