#requires -Version 7.4
param([Parameter(Mandatory)][string]$Parent)
$ErrorActionPreference='Stop'
$case=Join-Path (Resolve-Path -LiteralPath $Parent).Path ('zj-fixture-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $case | Out-Null
& (Join-Path $PSScriptRoot 'build.ps1') -Tests -Destination $case
Push-Location $case
$old=@{}
try{
 New-Item synthetic.flag -ItemType File | Out-Null
 $day='示例 work space\2025-01-10'
 foreach($folder in 'alpha\work','alpha\outputs','active','unknown\.git','dirty','linked','denied\restricted'){
 New-Item -ItemType Directory -Path (Join-Path $day $folder) | Out-Null
 }
 New-Item -ItemType Directory -Path 'another\2025-01-12\separate','outside' | Out-Null
 [IO.File]::WriteAllBytes("$case\$day\alpha\work\hello.cs",[byte[]]::new(11))
 [IO.File]::WriteAllBytes("$case\$day\alpha\outputs\sample.txt",[byte[]]::new(7))
 New-Item "$day\active\sample.lock" -ItemType File | Out-Null
 foreach($name in 'redirect',"$day\linked\jump","$day\escape"){
 New-Item -ItemType Junction -Path $name -Target "$case\outside" | Out-Null
 }
 $restricted="$case\$day\denied\restricted"
 $acl=Get-Acl -LiteralPath $restricted
 $saved=Get-Acl -LiteralPath $restricted
 $rule=[Security.AccessControl.FileSystemAccessRule]::new([Security.Principal.WindowsIdentity]::GetCurrent().User,'ListDirectory','Deny')
 $acl.AddAccessRule($rule)
 foreach($name in @((Get-ChildItem Env: | Where-Object Name -like 'GIT_*').Name)+@('GIT_CONFIG_NOSYSTEM','GIT_CONFIG_GLOBAL','GIT_TERMINAL_PROMPT')){
 if($name -and !$old.ContainsKey($name)){$old[$name]=[Environment]::GetEnvironmentVariable($name);[Environment]::SetEnvironmentVariable($name,$null)}
 }
 $env:GIT_CONFIG_NOSYSTEM='1'
 $env:GIT_CONFIG_GLOBAL='NUL'
 $env:GIT_TERMINAL_PROMPT='0'
 $repo="$case\$day\dirty"
 New-Item -ItemType Directory -Path empty-template | Out-Null
 git init -q "--template=$case\empty-template" "$repo"
 Set-Content "$repo\tracked.txt" 'fixture'
 git -C "$repo" add tracked.txt
 git -C "$repo" -c user.name=Fixture -c user.email=fixture@example.invalid commit -qm fixture
 if($LASTEXITCODE){throw 'fixture commit failed'}
 Add-Content "$repo\tracked.txt" 'changed'
 Set-Content "$repo\untracked.txt" 'untracked'
 $state=git -C "$repo" status --porcelain
 if(!($state -contains ' M tracked.txt') -or !($state -contains '?? untracked.txt') -or (git -C "$repo" remote)){throw 'dirty fixture invalid'}
 'PASS simulated Git repo with local-only commit, modified and untracked files'
 try{
 Set-Acl -LiteralPath $restricted -AclObject $acl
 & .\SyntheticTests.exe
 if($LASTEXITCODE){throw 'suite failed'}
 }finally{Set-Acl -LiteralPath $restricted -AclObject $saved}
}finally{
 foreach($key in $old.Keys){[Environment]::SetEnvironmentVariable($key,$old[$key])}
 Pop-Location
 Write-Output "Fixture retained at $case"
}
