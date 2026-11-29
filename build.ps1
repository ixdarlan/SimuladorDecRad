# Compila o DecRad com o compilador C# que já vem no Windows (.NET Framework 4.x).
# Não precisa instalar Visual Studio nem o SDK do .NET.
#
#   powershell -ExecutionPolicy Bypass -File build.ps1            gera DecRad.exe na raiz
#   powershell -ExecutionPolicy Bypass -File build.ps1 -Testes    também compila e roda os testes
param(
    [switch]$Testes,
    [string]$Saida = "DecRad.exe"
)
$ErrorActionPreference = "Stop"
$raiz = $PSScriptRoot
Set-Location $raiz

$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe" }
if (-not (Test-Path $csc)) { throw "Não encontrei o csc.exe do .NET Framework 4." }

$bin = Join-Path $raiz "bin"
New-Item -ItemType Directory -Force $bin | Out-Null

$recursos = @(Get-ChildItem "assets\fontes\*.ttf" | ForEach-Object { "/resource:assets\fontes\$($_.Name),fontes.$($_.Name)" })
$recursos += "/resource:assets\icone.ico,icone.ico"
$comum = @(Get-ChildItem "src" -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch "\\Interface\\" } |
           ForEach-Object { $_.FullName.Substring($raiz.Length + 1) })
$interface = @(Get-ChildItem "src\Interface" -Recurse -Filter *.cs | ForEach-Object { $_.FullName.Substring($raiz.Length + 1) })
$referencias = @("/r:System.dll", "/r:System.Core.dll", "/r:System.Drawing.dll", "/r:System.Windows.Forms.dll")
$opcoes = @("/nologo", "/utf8output", "/codepage:65001", "/optimize+", "/warn:4")

Write-Host "Compilando $Saida..."
& $csc @opcoes /target:winexe /win32icon:assets\icone.ico /win32manifest:app.manifest "/out:$Saida" @referencias @recursos @comum @interface
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar o $Saida." }

if ($Testes) {
    Write-Host "Compilando os testes..."
    $arquivosTeste = @(Get-ChildItem "testes" -Filter *.cs | ForEach-Object { "testes\$($_.Name)" })
    & $csc @opcoes /target:exe "/out:bin\Testes.exe" @referencias @recursos @comum @arquivosTeste
    if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar os testes." }
    & "bin\Testes.exe"
    if ($LASTEXITCODE -ne 0) { throw "Há testes falhando." }
}
