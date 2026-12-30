param([string]$Version)
$ErrorActionPreference = 'Stop'
$path = Join-Path $PSScriptRoot 'ConsultaSQL.cs'
$source = [IO.File]::ReadAllText($path)
$match = [regex]::Match($source, 'AssemblyInformationalVersion\("v(\d+\.\d+\.\d+)(?: - Build [^"]+| \u2022 build [^"]+)?"\)')
if (-not $match.Success) { throw 'Versão não encontrada.' }
$bridge = $match.Groups[1].Value -in @('0.2.92','0.2.93','0.2.94')
if ([string]::IsNullOrWhiteSpace($Version)) {
    if ($bridge) { $Version = '0.0.1' } else { $Version = $match.Groups[1].Value }
}
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Use uma versão como 0.0.1.' }
$parts = $Version.Split('.') | ForEach-Object { [int]$_ }
if (@($parts | Where-Object { $_ -gt 65534 }).Count -gt 0) { throw 'Componente de versão fora do intervalo.' }
$now = [DateTime]::UtcNow
$stamp = $now.ToString('yyyyMMdd-HHmm',[Globalization.CultureInfo]::InvariantCulture)
if ($Version -eq $match.Groups[1].Value -and $source.Contains("build $stamp")) {
    throw 'Já existe um build desta versão neste minuto. Aguarde o próximo minuto.'
}
$display = ([char]0x2022) + ' build ' + $stamp
foreach ($attribute in @('AssemblyVersion','AssemblyFileVersion')) {
    $pattern = '\b' + $attribute + '\("[^"]*"\)'
    if ([regex]::Matches($source,$pattern).Count -ne 1) { throw "Atributo inválido: $attribute" }
    $source = [regex]::Replace($source,$pattern,($attribute + '("' + $Version + '.0")'))
}
$source = [regex]::Replace($source,'AssemblyInformationalVersion\("[^"]*"\)',('AssemblyInformationalVersion("v' + $Version + ' ' + $display + '")'))
$source = [regex]::Replace($source,'\[assembly: System.Reflection.AssemblyDescription\("[^"]*"\)\]\r?\n','')
[IO.File]::WriteAllText($path,$source,(New-Object Text.UTF8Encoding($false)))
Write-Output "v$Version $display"
Write-Output "Tag para publicação autorizada: v$Version-build.$stamp"
