# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 66773
from pathlib import Path
import subprocess,sys,shutil
r=Path(__file__).resolve().parent.parent;src=r/'source';p=r/'package'
if (r/'KPort.ico').exists():
 p=r/'build/rebuilt';p.mkdir(parents=True,exist_ok=True)
 for name in ('KPort.ico','Launcher.xaml','Setup.xaml'):shutil.copy2(r/name,p/name)
(p/'source').mkdir(parents=True,exist_ok=True);(r/'validation').mkdir(exist_ok=True)
framework=Path(r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319');wpf=framework/'WPF'
cmd=[str(framework/'csc.exe'),'/nologo','/target:winexe','/optimize+','/platform:x64','/out:'+str(p/'KPort.exe'),'/win32icon:'+str(p/'KPort.ico')]
for a in ['System.dll','System.Core.dll','System.Xaml.dll','System.Web.Extensions.dll']:cmd.append('/reference:'+str(framework/a))
for a in ['WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll']:cmd.append('/reference:'+str(wpf/a))
cmd.append(str(src/'Launcher.cs'));subprocess.run(cmd,check=True)
for name in ['Launcher.cs','backend.py','build.py']:shutil.copy2(src/name,p/'source'/name)
subprocess.run([sys.executable,'-m','PyInstaller','--noconfirm','--onedir','--console','--name','KPort.Backend','--distpath',str(r/'build/backend-dist'),'--workpath',str(r/'build/backend-work'),'--specpath',str(src),str(src/'backend.py')],check=True,stdout=(r/'validation/pyinstaller-build.log').open('w'),stderr=subprocess.STDOUT)
for a in (r/'build/backend-dist/KPort.Backend').iterdir():
 out=p/a.name
 if a.is_dir():shutil.copytree(a,out,dirs_exist_ok=True)
 else:shutil.copy2(a,out)
print('Built launcher and self-contained backend')
