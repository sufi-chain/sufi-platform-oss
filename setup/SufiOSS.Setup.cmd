@echo off
set ROOT=%~dp0..
set GUI=%~dp0publish\win-x64\SufiOSS.Setup.exe
if exist "%GUI%" (
  start "" "%GUI%"
  exit /b 0
)
echo SufiOSS.Setup.exe is missing. Publish setup\SufiChain.SufiPlatform.SufiOSS.Setup.Gui first.
exit /b 2
