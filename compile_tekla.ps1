$plugin  = "MonPlugin"
$version = "2020"   # ← changer ici uniquement

# ── Chemins ───────────────────────────────────────────────────────────────────
$gac  = "C:\Windows\Microsoft.NET\assembly\GAC_MSIL"
$dest = "$env:APPDATA\Tekla Structures\$version\Plugins\$plugin\"

# Tekla <= 2022 → net48 / Tekla >= 2023 → net8.0-windows
$framework = if ([int]$version -ge 2023) { "net8.0-windows" } else { "net48" }

# ── Références GAC (construites automatiquement selon $version) ───────────────
$tok = "2f04dbe497b71114"
$v   = "$version.0.0.0"

$refs = @(
    "Tekla.Structures",
    "Tekla.Structures.Plugins",
    "Tekla.Structures.Dialog",
    "Tekla.Structures.Datatype",
    "Tekla.Structures.Model"
) | ForEach-Object {
    "    <Reference Include=`"$_`">`n      <HintPath>$gac\$_\v4.0_${v}__$tok\$_.dll</HintPath>`n      <Private>false</Private>`n    </Reference>"
}

# ── Nettoyage ─────────────────────────────────────────────────────────────────
Remove-Item -Recurse -Force "obj","bin" -ErrorAction SilentlyContinue

# ── Génération du .csproj ─────────────────────────────────────────────────────
@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>$framework</TargetFramework>
    <AssemblyName>$plugin</AssemblyName>
    <UseWindowsForms>true</UseWindowsForms>
    <UseWPF>false</UseWPF>
    <PlatformTarget>x64</PlatformTarget>
    <Nullable>disable</Nullable>
  </PropertyGroup>
  <ItemGroup>
$($refs -join "`n")
  </ItemGroup>
</Project>
"@ | Out-File -FilePath "$plugin.csproj" -Encoding utf8

# ── Build ─────────────────────────────────────────────────────────────────────
Write-Host ""
Write-Host "🔨 Build $plugin (Tekla $version / $framework)..." -ForegroundColor Cyan

dotnet build "$plugin.csproj" -c Release

if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Echec du build." -ForegroundColor Red
    exit 1
}

# ── Déploiement ───────────────────────────────────────────────────────────────
New-Item -ItemType Directory -Force -Path $dest | Out-Null
Copy-Item "bin\Release\$framework\$plugin.dll" $dest -Force

Write-Host ""
Write-Host "✅ $plugin déployé → $dest ($framework)" -ForegroundColor Green