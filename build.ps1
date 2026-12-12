#requires -Version 7.4
param([Parameter(Mandatory)][string]$Game)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$Game=(Resolve-Path -LiteralPath $Game).Path
New-Item -ItemType Directory -Force -Path "$root/build/Mods","$root/build/UserData" | Out-Null
$runtime=Get-ChildItem "$env:ProgramFiles\dotnet\shared\Microsoft.NETCore.App" -Directory -Filter '6.0.*' | Sort-Object {[version]$_.Name} -Descending | Select-Object -First 1 -ExpandProperty FullName
if(!$runtime){throw 'Install the .NET 6 x64 runtime.'}
$refs=@(Get-ChildItem "$runtime\*.dll" | Where-Object Name -NotLike "*.Native.dll" | Where-Object Name -Match '^(System.*|mscorlib|netstandard)\.dll$' | ForEach-Object FullName)
$refs+= 'MelonLoader','Il2CppInterop.Runtime' | ForEach-Object {"$Game\MelonLoader\net6\$_.dll"}
$refs+= 'Il2CppSenseGame.MonoEx','Il2CppSenseGame.Logic','Unity.InputSystem','UnityEngine.InputLegacyModule','UnityEngine.CoreModule','UnityEngine.UIModule','Il2Cppmscorlib','Il2CppSystem','Il2CppCinemachine' | ForEach-Object {"$Game\MelonLoader\Il2CppAssemblies\$_.dll"}
$refs=[Microsoft.CodeAnalysis.MetadataReference[]]($refs | ForEach-Object {[Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($_)})
$trees=[Microsoft.CodeAnalysis.SyntaxTree[]]('Packet','Core','Standalone','Settings' | ForEach-Object {[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText("$root\source\$_.cs"))})
$options=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary)
$c=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('AILimitCameraCore',$trees,$refs,$options)
$stream=[IO.MemoryStream]::new()
$result=$c.Emit($stream)
$result.Diagnostics | Where-Object Severity -ne Hidden | ForEach-Object ToString
if(!$result.Success){throw 'Build failed'}
[IO.File]::WriteAllBytes("$root\build\Mods\AILimitCameraCore.dll",$stream.ToArray())

Copy-Item -LiteralPath "$root/AILimitCamera.ini" -Destination "$root/build/UserData" -Force
Copy-Item -LiteralPath "$root/LICENSE","$root/THIRD-PARTY-NOTICES.md" -Destination "$root/build" -Force
