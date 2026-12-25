@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 1
if not exist bin mkdir bin
"%CSC%" /nologo /warnaserror /target:exe /out:bin\Tests.exe Tests.cs Gestures.cs WindowsKeys.cs Profiles.cs Shortcuts.cs DevApps.cs WorkApps.cs SocialApps.cs || exit /b 1
bin\Tests.exe || exit /b 1
"%CSC%" /nologo /warnaserror /optimize+ /target:winexe /win32icon:flick.ico /win32manifest:app.manifest /out:bin\Flick.exe Flick.cs Anywhere.cs Gestures.cs WindowsKeys.cs Desktop.cs Pocket.cs Universal.cs Visuals.cs Glass.cs Controls.cs Profiles.cs Shortcuts.cs DevApps.cs WorkApps.cs SocialApps.cs /lib:"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\WPF" /r:UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll Discovery.cs InstalledApps.cs KeymapSync.cs Studio.cs QuickAssign.cs Guide.cs || exit /b 1
"%CSC%" /nologo /warnaserror /define:FLICK_SMOKE /main:Smoke /win32icon:flick.ico /win32manifest:app.manifest /out:bin\Smoke.exe Flick.cs Anywhere.cs Gestures.cs WindowsKeys.cs Desktop.cs Pocket.cs Universal.cs Visuals.cs Glass.cs Controls.cs Profiles.cs Shortcuts.cs DevApps.cs WorkApps.cs SocialApps.cs /lib:"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\WPF" /r:UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll Discovery.cs InstalledApps.cs KeymapSync.cs Studio.cs QuickAssign.cs Guide.cs AppChecks.cs SafetyChecks.cs Smoke.cs || exit /b 1
bin\Smoke.exe || exit /b 1
echo Built bin\Flick.exe
