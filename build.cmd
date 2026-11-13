@echo off
setlocal DisableDelayedExpansion
pushd "%~dp0" || exit /b 1

rem Keep scratch under the cleanup-excluded _code root, with a short Windows
rem prefix so deeply nested shared-task revision paths retain their path budget.
rem Nested launchers reuse this base rather than adding another nested prefix.
if not defined DOTASK_DEV_TEMP_ROOT set "DOTASK_DEV_TEMP_ROOT=%CD:~0,2%\tmp\_code"
rem CMD directory builtins need native separators, including caller overrides.
set "DOTASK_DEV_TEMP_ROOT=%DOTASK_DEV_TEMP_ROOT:/=\%"
if not exist "%DOTASK_DEV_TEMP_ROOT%" mkdir "%DOTASK_DEV_TEMP_ROOT%" 2>nul
if not exist "%DOTASK_DEV_TEMP_ROOT%" (
  >&2 echo Could not create the protected development temporary directory.
  popd
  exit /b 1
)
set "TEMP=%DOTASK_DEV_TEMP_ROOT%"
set "TMP=%DOTASK_DEV_TEMP_ROOT%"
if not defined GOCACHE set "GOCACHE=%CD:~0,2%\tmp\_code\dotask\go\objects"
if not defined GOTMPDIR set "GOTMPDIR=%DOTASK_DEV_TEMP_ROOT%"
rem Mirror this physical checkout path; preserve an explicit caller override.
if not defined CARGO_TARGET_DIR set "CARGO_TARGET_DIR=/tmp/_code/%CD::=%/target"

:create_temp
set "dotask_bootstrap_dir=%TEMP%\dotask-bootstrap-%RANDOM%-%RANDOM%"
if exist "%dotask_bootstrap_dir%" goto create_temp
mkdir "%dotask_bootstrap_dir%" 2>nul
if errorlevel 1 (
  >&2 echo Could not create the temporary bootstrap directory.
  popd
  exit /b 1
)

rem Stage a physical native runner; task compilation prepares SDKs as needed.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File ".tasks\misc\prepare-bootstrap.ps1" -Destination "%dotask_bootstrap_dir%"
set "dotask_exit_code=%errorlevel%"
if not "%dotask_exit_code%"=="0" goto cleanup
set "DOTASK_SOURCE_RUST_SDK=%CD%\src\dotask-sdk"
set "DOTASK_SOURCE_ROOT=%CD%"
set "DOTASK_SOURCE_SDK_STAGE=%dotask_bootstrap_dir%\sdk"
"%dotask_bootstrap_dir%\dotask.exe" %*
set "dotask_exit_code=%errorlevel%"
goto cleanup

:cleanup
rmdir /s /q "%dotask_bootstrap_dir%"
popd
exit /b %dotask_exit_code%
