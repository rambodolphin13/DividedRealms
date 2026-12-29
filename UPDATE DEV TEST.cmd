@echo off
rem Build this checkout and copy what changed into the dev test folder (source/tools/dev_test_install.py).
rem The folder is DR_DEV_TEST if set, else DividedRealms-test beside the main checkout. Nothing is started.
rem Arguments are passed on, e.g. --world-workshop, --no-build, or --seed <package zip> for the first run.
python "%~dp0source\tools\dev_test_install.py" %*
if errorlevel 1 echo. & echo The update stopped: see the message above.
pause
