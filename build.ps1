#requires -Version 7.4
param([switch]$Tests,[string]$Destination=$PSScriptRoot)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$files=@('app.cs','material.cs','scanner.cs','preview.cs')
$name='Zhanjian'
if($Tests){$files+='tests.cs';$name='SyntheticTests'}
$trees=[Microsoft.CodeAnalysis.SyntaxTree[]]@(
 foreach($f in $files){
 $body=[IO.File]::ReadAllText((Join-Path $root $f))
 if($Tests){$body="#define SYNTHETIC"+[Environment]::NewLine+$body}
 [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($body,$null,$f,[Text.Encoding]::UTF8)
 })
$refs=[Microsoft.CodeAnalysis.MetadataReference[]]@(
 foreach($f in 'mscorlib','System','System.Core','System.Xml','System.Management','System.Xaml','WPF\PresentationFramework','WPF\PresentationCore','WPF\WindowsBase'){
 [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile((Join-Path $framework "$f.dll"))
 })
$options=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::WindowsApplication)
$options=$options.WithDeterministic($true).WithPlatform([Microsoft.CodeAnalysis.Platform]::X64).WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release)
if($Tests){$options=$options.WithMainTypeName('Suite').WithOutputKind([Microsoft.CodeAnalysis.OutputKind]::ConsoleApplication)}
$c=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create($name,$trees,$refs,$options)
$resources=[Microsoft.CodeAnalysis.ResourceDescription[]]@(
 foreach($id in 'view.xaml','light.xaml','dark.xaml','mark.png'){
 $file=Join-Path $root $id
 $getter={ [IO.File]::OpenRead($file) }.GetNewClosure()
 [Microsoft.CodeAnalysis.ResourceDescription]::new($id,[Func[IO.Stream]]$getter,$true)
 })
$ico=[IO.File]::OpenRead((Join-Path $root 'app.ico'))
$native=$c.CreateDefaultWin32Resources($true,$false,$null,$ico)
$memory=[IO.MemoryStream]::new()
try{
 $result=$c.Emit($memory,$null,$null,$native,$resources,$null,[Threading.CancellationToken]::None)
 if(!$result.Success){throw ($result.Diagnostics -join [Environment]::NewLine)}
 $output=Join-Path $Destination "$name.exe"
 [IO.File]::WriteAllBytes($output,$memory.ToArray())
 Get-FileHash -LiteralPath $output -Algorithm SHA256
}finally{$ico.Dispose();$native.Dispose();$memory.Dispose()}
