param([string]$Version)
$ErrorActionPreference = 'Stop'
$path = Join-Path $PSScriptRoot 'ConsultaSQL.cs'
$source = [IO.File]::ReadAllText($path)
$match = [regex]::Match($source, 'AssemblyInformationalVersion\("v(\d+\.\d+\.\d+) - Build [^"]+"\)')
if (-not $match.Success) { throw 'Versão com build não encontrada.' }
if ([string]::IsNullOrWhiteSpace($Version)) { $Version = $match.Groups[1].Value }
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Use uma versão como 0.0.1.' }
$parts = $Version.Split('.') | ForEach-Object { [int]$_ }
if (@($parts | Where-Object { $_ -gt 65534 }).Count -gt 0) { throw 'Componente de versão fora do intervalo.' }
$now = [DateTime]::UtcNow
$stamp = $now.ToString('yyyyMMddHHmmss',[Globalization.CultureInfo]::InvariantCulture)
$display = $now.ToString('yyyy-MM-dd HH:mm:ss',[Globalization.CultureInfo]::InvariantCulture) + ' UTC'
foreach ($attribute in @('AssemblyVersion','AssemblyFileVersion')) {
    $pattern = '\b' + $attribute + '\("[^"]*"\)'
    if ([regex]::Matches($source,$pattern).Count -ne 1) { throw "Atributo inválido: $attribute" }
    $source = [regex]::Replace($source,$pattern,($attribute + '("' + $Version + '.0")'))
}
$source = [regex]::Replace($source,'AssemblyInformationalVersion\("[^"]*"\)',('AssemblyInformationalVersion("v' + $Version + ' - Build ' + $display + '")'))
[IO.File]::WriteAllText($path,$source,(New-Object Text.UTF8Encoding($false)))
Write-Output "v$Version - Build $display"
Write-Output "Tag para publicação autorizada: v$Version-build.$stamp"
