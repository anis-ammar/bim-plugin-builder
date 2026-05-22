$plugin    = "iCAD"
$version   = "2020"  # ← changer ici uniquement
$revitRoot = "C:\Program Files\Autodesk"
$addinsRoot = "C:\ProgramData\Autodesk\Revit\Addins"

if ([int]$version -ge 2025) { $framework = "net8.0-windows" } else { $framework = "net48" }

$revitDLL = "$revitRoot\Revit $version"
$dest     = "$addinsRoot\$version\"

Remove-Item -Recurse -Force "obj","bin" -ErrorAction SilentlyContinue

@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>$framework</TargetFramework>
    <AssemblyName>$plugin</AssemblyName>
    <UseWindowsForms>true</UseWindowsForms>
    <UseWPF>true</UseWPF>
    <PlatformTarget>x64</PlatformTarget>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="RevitAPI">
      <HintPath>$revitDLL\RevitAPI.dll</HintPath>
      <Private>false</Private>
    </Reference>
    <Reference Include="RevitAPIUI">
      <HintPath>$revitDLL\RevitAPIUI.dll</HintPath>
      <Private>false</Private>
    </Reference>
  </ItemGroup>
</Project>
"@ | Out-File -FilePath "$plugin.csproj" -Encoding utf8

@"
<?xml version="1.0" encoding="utf-8"?>
<RevitAddIns>
  <AddIn Type="Application">
    <Name>$plugin</Name>
    <FullClassName>$plugin.MonApplication</FullClassName>
    <Assembly>$addinsRoot\$version\$plugin.dll</Assembly>
    <AddInId>A1B2C3D4-E5F6-7890-ABCD-EF1234567890</AddInId>
    <VendorId>iCAD</VendorId>
  </AddIn>
</RevitAddIns>
"@ | Out-File -FilePath "$plugin.addin" -Encoding utf8

dotnet build "$plugin.csproj" -c Release

Copy-Item "bin\Release\$framework\$plugin.dll" $dest -Force
Copy-Item "$plugin.addin"                      $dest -Force

Write-Host "✅ Plugin $plugin déployé dans $dest ($framework)"