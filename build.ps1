$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$dest = Join-Path (Split-Path $PSScriptRoot) 'outputs\AltKeys'
[void][System.IO.Directory]::CreateDirectory($dest)
$sources = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | ForEach-Object FullName)
$compilerArgs = @(
    '/nologo', '/target:winexe', '/platform:anycpu', '/optimize+', '/codepage:65001', '/checked+',
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll',
    '/r:System.Xml.dll', '/r:System.Xml.Linq.dll',
    "/win32manifest:$PSScriptRoot\app.manifest", "/win32icon:$PSScriptRoot\app.ico",
    "/out:$dest\AltKeys.exe"
)
& $compiler @compilerArgs @sources
if ($LASTEXITCODE -ne 0) { throw "Compiler exit code $LASTEXITCODE" }
Get-Item -LiteralPath (Join-Path $dest 'AltKeys.exe') | Select-Object FullName, Length
