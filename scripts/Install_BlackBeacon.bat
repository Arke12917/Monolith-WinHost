@echo off
setlocal
cd /d "%~dp0"
py -3 --version >nul 2>&1
if %errorlevel%==0 (
    py -3 "%~dp0install.py" %*
    goto :done
)
python --version >nul 2>&1
if %errorlevel%==0 (
    python "%~dp0install.py" %*
    goto :done
)
echo ERROR: Python 3 is required. Please install Python 3.10+ from python.org and re-run.
pause
exit /b 1
:done
if %errorlevel% neq 0 if "%~1"=="" pause
exit /b %errorlevel%
