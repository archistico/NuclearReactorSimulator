@echo off
setlocal EnableExtensions
set "ROOT=%~dp0.."
cd /d "%ROOT%"
if errorlevel 1 exit /b 1
if not exist "NuclearReactorSimulator.sln" exit /b 1

set "PROJECT=tests\NuclearReactorSimulator.Application.Tests\NuclearReactorSimulator.Application.Tests.csproj"
set "SUMMARY=%CD%\artifacts\r6-v10-production\01-v10-production.summary.txt"
if exist "%SUMMARY%" del "%SUMMARY%"

echo Running exact-v10 desktop production audit...
echo Exact-v10 must be the default, healthy for 120 s and identical to the plant qualified by contracts 118-122.
dotnet test --project "%PROJECT%" --configuration Debug --no-build -- ^
  --explicit only ^
  --filter-trait "Category=R6ExactV10Production" ^
  --parallel none
if errorlevel 1 exit /b 1

if not exist "%SUMMARY%" (
  echo ERROR: expected exact-v10 production summary missing.
  exit /b 2
)
type "%SUMMARY%"
exit /b 0
