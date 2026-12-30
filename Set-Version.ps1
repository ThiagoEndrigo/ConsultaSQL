param([string]$Version, [string]$InternalVersion)
$ErrorActionPreference = 'Stop'
function Get-RecifeBuildStamp {
    # Recife uses UTC-03:00.
    return [DateTimeOffset]::UtcNow.ToOffset([TimeSpan]::FromHours(-3)).ToString('yyyyMMdd-HHmm',[Globalization.CultureInfo]::InvariantCulture)
}
$path = Join-Path $PSScriptRoot 'ConsultaSQL.cs'
$source = [IO.File]::ReadAllText($path)
$legacy = [regex]::Match($source,'AssemblyInformationalVersion\("v(0\.2\.(\d+))"\)')
if ($legacy.Success) {
    $current = [int]$legacy.Groups[2].Value
    if ([string]::IsNullOrWhiteSpace($InternalVersion)) { $InternalVersion = "0.2.$($current + 1)" }
    if ($InternalVersion -notmatch '^0\.2\.(\d+)$' -or [int]$Matches[1] -le $current -or [int]$Matches[1] -gt 65534) {
        throw 'Informe uma versão interna superior, como 0.2.95.'
    }
    $displayMatch = [regex]::Match($source,'AssemblyDescription\("v(\d+\.\d+\.\d+) [*•] build ')
    if ([string]::IsNullOrWhiteSpace($Version)) {
        if ($displayMatch.Success) { $Version = $displayMatch.Groups[1].Value } else { $Version = '0.0.2' }
    }
    if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Use uma versão visual como 0.0.2.' }
    $stamp = Get-RecifeBuildStamp
    foreach ($attribute in @('AssemblyVersion','AssemblyFileVersion')) {
        $pattern = '\b' + $attribute + '\("[^"]*"\)'
        $source = [regex]::Replace($source,$pattern,($attribute + '("' + $InternalVersion + '.0")'))
    }
    $source = [regex]::Replace($source,'AssemblyInformationalVersion\("[^"]*"\)',('AssemblyInformationalVersion("v' + $InternalVersion + '")'))
    $description = 'AssemblyDescription("v' + $Version + ' ' + [char]0x2022 + ' build ' + $stamp + '")'
    if ([regex]::IsMatch($source,'AssemblyDescription\("[^"]*"\)')) {
        $source = [regex]::Replace($source,'AssemblyDescription\("[^"]*"\)',$description)
    } else {
        $source = [regex]::Replace($source,'(AssemblyInformationalVersion\("[^"]*"\)\])',('$1' + [Environment]::NewLine + '[assembly: System.Reflection.' + $description + ']'))
    }
    [IO.File]::WriteAllText($path,$source,(New-Object Text.UTF8Encoding($true)))
    Write-Output "v$Version $([char]0x2022) build $stamp (interno v$InternalVersion)"
    Write-Output "Tag para publicação autorizada: v$InternalVersion"
    return
}

$match = [regex]::Match($source, 'AssemblyInformationalVersion\("v(\d+\.\d+\.\d+)(?: - Build [^"]+| \u2022 build [^"]+)?"\)')
if (-not $match.Success) { throw 'Versão não encontrada.' }
$bridge = $match.Groups[1].Value -in @('0.2.92','0.2.93','0.2.94')
if ([string]::IsNullOrWhiteSpace($Version)) {
    if ($bridge) { $Version = '0.0.1' } else { $Version = $match.Groups[1].Value }
}
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Use uma versão como 0.0.1.' }
$parts = $Version.Split('.') | ForEach-Object { [int]$_ }
if (@($parts | Where-Object { $_ -gt 65534 }).Count -gt 0) { throw 'Componente de versão fora do intervalo.' }
$stamp = Get-RecifeBuildStamp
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
