<#
.SYNOPSIS
    Publica o DevFlow para Windows e cria o atalho "DevFlow" na Área de Trabalho.

.DESCRIPTION
    1. Fecha o DevFlow, se estiver aberto.
    2. Faz uma cópia de segurança do devflow.db (os dados NUNCA são apagados).
    3. Publica em Release (self-contained, sem MSIX) numa pasta temporária.
    4. Só se a publicação der certo, troca os arquivos do app em %LOCALAPPDATA%\DevFlow\app.
    5. Cria/atualiza os atalhos na Área de Trabalho e no Menu Iniciar.

    Para atualizar o app depois, é só rodar este script de novo.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1
#>
[CmdletBinding()]
param(
    # Pasta onde o app fica instalado.
    [string]$Destino = (Join-Path $env:LOCALAPPDATA 'DevFlow\app'),

    # Arquitetura do Windows (win-arm64 para computadores ARM).
    [ValidateSet('win-x64', 'win-arm64')]
    [string]$Runtime = 'win-x64',

    # Não cria os atalhos.
    [switch]$SemAtalho
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Passo([string]$texto) {
    Write-Host ''
    Write-Host "==> $texto" -ForegroundColor DarkYellow
}

$raiz = Split-Path -Parent $PSScriptRoot
$projeto = Join-Path $raiz 'src\DevFlow.App\DevFlow.App.csproj'
$pastaDevFlow = Split-Path -Parent $Destino
$temporaria = Join-Path $pastaDevFlow '_publicando'
$copiasBanco = Join-Path $pastaDevFlow 'backups-banco'

# ---------------------------------------------------------------------------
# 0. Pré-requisitos
# ---------------------------------------------------------------------------
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'O .NET SDK não foi encontrado. Instale o .NET SDK e rode: dotnet workload install maui-windows --source https://api.nuget.org/v3/index.json'
}

# Versão do .NET definida em Directory.Build.props (ex.: net10.0).
$props = Get-Content (Join-Path $raiz 'Directory.Build.props') -Raw
if ($props -notmatch '<DevFlowDotNet>\s*(.+?)\s*</DevFlowDotNet>') {
    throw 'Não encontrei <DevFlowDotNet> em Directory.Build.props.'
}
$framework = "$($Matches[1])-windows10.0.19041.0"

# ---------------------------------------------------------------------------
# 1. Fecha o app aberto (os arquivos ficam presos enquanto ele roda)
# ---------------------------------------------------------------------------
$abertos = @(Get-Process -Name 'DevFlow' -ErrorAction SilentlyContinue)
if ($abertos.Count -gt 0) {
    Passo 'Fechando o DevFlow aberto...'
    $abertos | ForEach-Object { [void]$_.CloseMainWindow() }
    Start-Sleep -Seconds 3
    Get-Process -Name 'DevFlow' -ErrorAction SilentlyContinue | Stop-Process -Force
}

# ---------------------------------------------------------------------------
# 2. Cópia de segurança do banco (FileSystem.AppDataDirectory fica dentro de %LOCALAPPDATA%)
# ---------------------------------------------------------------------------
Passo 'Procurando o banco (devflow.db) para fazer uma cópia de segurança...'
# Local padrão (definido em Platforms\Windows\Package.appxmanifest).
$bancoPadrao = Join-Path $env:LOCALAPPDATA 'DevFlow\com.devflow.app\Data\devflow.db'
$bancos = @(Get-Item -LiteralPath $bancoPadrao -ErrorAction SilentlyContinue)
if ($bancos.Count -eq 0) {
    # Plano B: procura em outras pastas de %LOCALAPPDATA% (ex.: versões antigas).
    $bancos = @(
        Get-ChildItem -Path $env:LOCALAPPDATA -Directory -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -notin @('Packages', 'Temp', 'Microsoft') } |
            ForEach-Object { Get-ChildItem -Path $_.FullName -Filter 'devflow.db' -File -Recurse -Depth 4 -ErrorAction SilentlyContinue }
    )
}
if ($bancos.Count -eq 0) {
    Write-Host '   Nenhum banco encontrado (primeira instalação).'
}
else {
    New-Item -ItemType Directory -Force -Path $copiasBanco | Out-Null
    $carimbo = Get-Date -Format 'yyyyMMdd-HHmmss'
    $i = 0
    foreach ($banco in $bancos) {
        $i++
        $copia = Join-Path $copiasBanco "devflow-$carimbo-$i.db"
        Copy-Item -LiteralPath $banco.FullName -Destination $copia
        Write-Host "   $($banco.FullName)"
        Write-Host "   -> cópia em $copia"
    }
    # Guarda só as 20 cópias mais recentes.
    Get-ChildItem -Path $copiasBanco -Filter 'devflow-*.db' |
        Sort-Object LastWriteTime -Descending |
        Select-Object -Skip 20 |
        Remove-Item -Force
}

# ---------------------------------------------------------------------------
# 3. Publica numa pasta temporária
# ---------------------------------------------------------------------------
Passo "Publicando ($framework, $Runtime, Release)... isso leva alguns minutos."
if (Test-Path $temporaria) { Remove-Item $temporaria -Recurse -Force }

& dotnet publish $projeto `
    -c Release `
    -f $framework `
    -r $Runtime `
    --self-contained true `
    -p:WindowsPackageType=None `
    -p:WindowsAppSDKSelfContained=true `
    -o $temporaria

if ($LASTEXITCODE -ne 0) {
    throw 'A publicação falhou. A instalação atual não foi alterada. Confira se o workload MAUI está instalado (PowerShell como administrador): dotnet workload install maui-windows --source https://api.nuget.org/v3/index.json'
}

# ---------------------------------------------------------------------------
# 4. Troca os arquivos do app (nunca mexe em arquivos .db)
# ---------------------------------------------------------------------------
Passo "Instalando em $Destino..."
New-Item -ItemType Directory -Force -Path $Destino | Out-Null
& robocopy $temporaria $Destino /MIR /XF *.db *.db-wal *.db-shm /R:2 /W:2 /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) {
    throw "Falha ao copiar os arquivos (robocopy saiu com código $LASTEXITCODE)."
}
Remove-Item $temporaria -Recurse -Force

$exe = Join-Path $Destino 'DevFlow.exe'
if (-not (Test-Path $exe)) { throw "Não encontrei $exe depois da publicação." }

# ---------------------------------------------------------------------------
# 5. Atalhos
# ---------------------------------------------------------------------------
if (-not $SemAtalho) {
    Passo 'Criando os atalhos...'
    $icone = Join-Path $Destino 'devflow.ico'
    if (-not (Test-Path $icone)) { $icone = $exe }

    $shell = New-Object -ComObject WScript.Shell
    $locais = @(
        [Environment]::GetFolderPath('Desktop'),
        [Environment]::GetFolderPath('Programs')
    )
    foreach ($pasta in $locais) {
        $atalho = $shell.CreateShortcut((Join-Path $pasta 'DevFlow.lnk'))
        $atalho.TargetPath = $exe
        $atalho.WorkingDirectory = $Destino
        $atalho.IconLocation = "$icone,0"
        $atalho.Description = 'DevFlow - quadro das minhas tarefas'
        $atalho.Save()
        Write-Host "   $(Join-Path $pasta 'DevFlow.lnk')"
    }
}

Write-Host ''
Write-Host 'Pronto! Abra o DevFlow pelo atalho na Área de Trabalho.' -ForegroundColor Green
Write-Host "App instalado em: $Destino"
Write-Host 'O caminho do banco aparece no app, em Sobre/Backup.'
