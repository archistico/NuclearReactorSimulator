@echo off
setlocal EnableExtensions
cd /d "%~dp0.."
if errorlevel 1 exit /b 1
powershell -NoProfile -ExecutionPolicy Bypass -File "eng\validate-m10-final-closure.ps1" -RepositoryRoot "%CD%"
exit /b %ERRORLEVEL%
