param(
    [string]$Version,
    [ValidateRange(0,65534)][int]$Build = 0
)
$ErrorActionPreference = 'Stop'
$path = Join-Path $PSScriptRoot 'ConsultaSQL.cs'
$source = [IO.File]::ReadAllText($path)
$match = [regex]::Match($source, 'AssemblyInformationalVersion\("v(\d+\.\d+\.\d+) - Build (\d+)"\)')
if (-not $match.Success) { throw 'Versão com build não encontrada em ConsultaSQL.cs.' }
$currentVersion = $match.Groups[1].Value
$currentBuild = [int]$match.Groups[2].Value
if ([string]::IsNullOrWhiteSpace($Version)) { $Version = $currentVersion }
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Use uma versão como 0.0.1.' }
$parts = $Version.Split('.') | ForEach-Object { [int]$_ }
if (@($parts | Where-Object { $_ -gt 65534 }).Count -gt 0) { throw 'Componente de versão fora do intervalo.' }
if ($Build -eq 0) {
    if ($Version -eq $currentVersion) { $Build = $currentBuild + 1 }
    else { $Build = 1 }
}
if ($Build -gt 65534) { throw 'Limite de build atingido. Informe uma nova versão.' }
$assemblyVersion = "$Version.$Build"
foreach ($attribute in @('AssemblyVersion','AssemblyFileVersion')) {
    $pattern = '\b' + $attribute + '\("[^"]*"\)'
    if ([regex]::Matches($source,$pattern).Count -ne 1) { throw "Atributo inválido: $attribute" }
    $source = [regex]::Replace($source,$pattern,($attribute + '("' + $assemblyVersion + '")'))
}
$source = [regex]::Replace($source,'AssemblyInformationalVersion\("[^"]*"\)',('AssemblyInformationalVersion("v' + $Version + ' - Build ' + $Build + '")'))
[IO.File]::WriteAllText($path,$source,(New-Object Text.UTF8Encoding($false)))
Write-Output "v$Version - Build $Build"
Write-Output "Tag para publicação autorizada: v$Version-build.$Build"
