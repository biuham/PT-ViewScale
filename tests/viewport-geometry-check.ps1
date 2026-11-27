$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$dll = Join-Path $root 'src/PTViewScale/bin/Release/net10.0-windows/PTViewScale.dll'
if (!(Test-Path $dll)) { throw 'Build Release before running this check.' }
$dir = Join-Path $env:TEMP ("viewport-check-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path $dir | Out-Null
try {
    $escaped = [System.Security.SecurityElement]::Escape($dll)
    [IO.File]::WriteAllText((Join-Path $dir 'check.csproj'), "<Project Sdk=`"Microsoft.NET.Sdk`"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0-windows</TargetFramework><UseWPF>true</UseWPF></PropertyGroup><ItemGroup><Reference Include=`"PTViewScale`"><HintPath>$escaped</HintPath></Reference></ItemGroup></Project>")
    $code = @'
using System;
using PTViewScale.UI;
class Check {
 static void Near(double a, double b) { if (Math.Abs(a-b) > 1e-6) throw new Exception($"Expected {b}, got {a}"); }
 static void Main() {
  foreach (var t in new[] { (2560d,1440d,"16:9"), (2560d,720d,"32:9"), (1920d,360d,"16:3"), (2560d,360d,"64:9"), (2520d,1080d,"7:3"), (2560d,1080d,"64:27"), (1920d,1440d,"4:3"), (1800d,1440d,"5:4"), (1920d,600d,"16:5"), (3840d,1080d,"32:9"), (3200d,360d,"80:9") }) {
   var v=ViewportGeometry.Compute(800,450,2560,1440,t.Item1,t.Item2);
   double s=Math.Min(800/Math.Max(2560,t.Item1),450/Math.Max(1440,t.Item2));
   Near(v.DisplayWidth,2560*s); Near(v.DisplayHeight,1440*s); Near(v.ViewportWidth,t.Item1*s); Near(v.ViewportHeight,t.Item2*s);
   Near(v.ViewportX,(800-v.ViewportWidth)/2); Near(v.ViewportY,(450-v.ViewportHeight)/2);
   Near(v.HeightPercentOfNative,100*t.Item2/1440); Near(v.WidthPercentOfNative,100*t.Item1/2560); Near(v.RatioVs169,t.Item1/t.Item2/(16d/9));
   if(v.ReducedAspectLabel!=t.Item3 || v.LabelFitsInside!=(v.ViewportHeight>=34 && v.ViewportWidth>=72)) throw new Exception("label mismatch");
  }
  var over=ViewportGeometry.Compute(800,450,2560,1440,3200,360);
  Near(over.ViewportWidth/over.DisplayWidth,3200d/2560d);
  Near(over.ViewportHeight/over.DisplayHeight,360d/1440d);
  if(over.ViewportWidth>800+1e-6 || over.ViewportHeight>450+1e-6) throw new Exception("oversized clipped");
  foreach (double dpi in new[] { 1.0, 1.25, 1.5, 1.75, 2.0 }) {
   double aw=800d/dpi, ah=450d/dpi;
   foreach (var t in new[] { (2560d,1440d), (2560d,720d), (2560d,480d), (2560d,360d), (2560d,1080d), (1920d,1440d), (1800d,1440d), (3200d,360d) }) {
    var v=ViewportGeometry.Compute(aw,ah,2560,1440,t.Item1,t.Item2);
    Near(v.DisplayWidth/v.DisplayHeight,2560d/1440d);
    Near(v.ViewportWidth/v.ViewportHeight,t.Item1/t.Item2);
    Near(v.ViewportWidth/v.DisplayWidth,t.Item1/2560d);
    Near(v.ViewportHeight/v.DisplayHeight,t.Item2/1440d);
    if(v.ViewportWidth>aw+1e-6 || v.ViewportHeight>ah+1e-6 || v.DisplayWidth>aw+1e-6 || v.DisplayHeight>ah+1e-6) throw new Exception("dpi stage overflow");
    if(v.LabelFitsInside!=(v.ViewportHeight>=34 && v.ViewportWidth>=72)) throw new Exception("dpi label mismatch");
   }
  }
  if(ViewportGeometry.Compute(320,120,2560,1440,2560,360).LabelFitsInside) throw new Exception("thin band label should move outside");
  Near(ViewportGeometry.Compute(800,450,2560,1440,2560,360).ViewportHeight/450,0.25);
  foreach(double n in new[]{0d,-1d,double.NaN,double.PositiveInfinity}) if(ViewportGeometry.Compute(n,450,2560,1440,2560,360).DisplayWidth!=0) throw new Exception("invalid input");
  Console.WriteLine("PASS: viewport geometry cases, oversized ratio, DPI stages, and invalid inputs");
 }
}
'@
    [IO.File]::WriteAllText((Join-Path $dir 'Program.cs'), $code)
    $env:DOTNET_ROOT = 'C:\Users\LENOVO\.dotnet'
    & "$env:DOTNET_ROOT\dotnet.exe" run --project (Join-Path $dir 'check.csproj') -c Release --nologo
    if ($LASTEXITCODE -ne 0) { throw "Geometry check failed ($LASTEXITCODE)." }
} finally { Remove-Item -LiteralPath $dir -Recurse -Force }
