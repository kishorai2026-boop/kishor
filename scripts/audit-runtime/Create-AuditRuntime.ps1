[CmdletBinding()]
param([string]$RepositoryRoot="C:\NoviqRTG")
$ErrorActionPreference="Stop";$PackageRoot=Split-Path -Parent $MyInvocation.MyCommand.Path
$files=@(
"backend/src/Noviq.Rtg.Application/Audit/PagedResult.cs",
"backend/src/Noviq.Rtg.Application/Audit/AuditEventListItem.cs",
"backend/src/Noviq.Rtg.Application/Audit/IAuditQueryService.cs",
"backend/src/Noviq.Rtg.Infrastructure/Audit/IRequestAuditContext.cs",
"backend/src/Noviq.Rtg.Infrastructure/Audit/HttpRequestAuditContext.cs",
"backend/src/Noviq.Rtg.Infrastructure/Audit/AuditQueryService.cs",
"backend/src/Noviq.Rtg.Infrastructure/Audit/AuditRuntimeExtensions.cs",
"backend/src/Noviq.Rtg.Infrastructure/Persistence/Interceptors/AuditableEntityInterceptor.cs",
"backend/src/Noviq.Rtg.Api/Middleware/CorrelationIdMiddleware.cs",
"backend/src/Noviq.Rtg.Api/Endpoints/AuditEndpoints.cs")
foreach($r in $files){$s=Join-Path $PackageRoot $r;$d=Join-Path $RepositoryRoot $r;New-Item -ItemType Directory -Force -Path (Split-Path $d -Parent)|Out-Null;Copy-Item $s $d -Force;Write-Host "Created: $r"}
$depPath=Join-Path $RepositoryRoot "backend/src/Noviq.Rtg.Infrastructure/DependencyInjection.cs";$dep=Get-Content -Raw $depPath
if($dep -notmatch "Persistence\.Interceptors"){$dep=$dep.Replace("using Noviq.Rtg.Infrastructure.Persistence;","using Noviq.Rtg.Infrastructure.Persistence;`r`nusing Noviq.Rtg.Infrastructure.Persistence.Interceptors;")}
if($dep -notmatch "GetRequiredService<AuditableEntityInterceptor>"){$dep=$dep.Replace("var databaseOptions = serviceProvider","dbContextOptions.AddInterceptors(`r`n                    serviceProvider.GetRequiredService<AuditableEntityInterceptor>());`r`n`r`n                var databaseOptions = serviceProvider")}
[IO.File]::WriteAllText($depPath,$dep,[Text.UTF8Encoding]::new($false))
$programPath=Join-Path $RepositoryRoot "backend/src/Noviq.Rtg.Api/Program.cs";$program=Get-Content -Raw $programPath
if($program -notmatch "Api\.Middleware"){$program=$program.Replace("using Noviq.Rtg.Api.Endpoints;","using Noviq.Rtg.Api.Endpoints;`r`nusing Noviq.Rtg.Api.Middleware;")}
if($program -notmatch "Infrastructure\.Audit"){$program=$program.Replace("using Noviq.Rtg.Infrastructure.Authentication;","using Noviq.Rtg.Infrastructure.Authentication;`r`nusing Noviq.Rtg.Infrastructure.Audit;")}
if($program -notmatch "AddAuditRuntime\(\)"){$program=$program.Replace("builder.Services.AddInfrastructure(builder.Configuration);","builder.Services.AddAuditRuntime();`r`nbuilder.Services.AddInfrastructure(builder.Configuration);")}
if($program -notmatch "CorrelationIdMiddleware"){$program=$program.Replace("app.UseAuthentication();","app.UseMiddleware<CorrelationIdMiddleware>();`r`n`r`napp.UseAuthentication();")}
if($program -notmatch "MapAuditEndpoints\(\)"){$program=$program.Replace("app.MapRoleManagementEndpoints();","app.MapRoleManagementEndpoints();`r`napp.MapAuditEndpoints();")}
[IO.File]::WriteAllText($programPath,$program,[Text.UTF8Encoding]::new($false))
Write-Host "Updated DependencyInjection.cs and Program.cs";Write-Host "Next: dotnet build .\backend\Noviq.Rtg.Server.slnx"
