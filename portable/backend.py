# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 66773
"""KPort portable supervisor. No original game files or user saves are distributed."""
from pathlib import Path
import argparse, contextlib, datetime as dt, hashlib, json, os, re, shutil, struct, subprocess, sys, time, traceback
import psutil

ROOT=Path(sys.executable).resolve().parent if getattr(sys,'frozen',False) else Path(__file__).resolve().parent
def read(path):return json.loads(path.read_text(encoding='utf-8-sig'))
def write(path,value):
    path.parent.mkdir(parents=True,exist_ok=True)
    tmp=path.with_name(path.name+'.tmp');tmp.write_text(json.dumps(value,indent=2,ensure_ascii=False)+'\n',encoding='utf-8');os.replace(tmp,path)
def sha(path):
    with path.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def state(message,running=False,**extra):write(ROOT/'state.json',dict(message=message,running=running,utc=dt.datetime.now(dt.timezone.utc).isoformat(),**extra))
def contained(base,relative):
    p=(base/relative).resolve()
    if Path(relative).is_absolute() or not p.is_relative_to(base.resolve()):raise ValueError('Ungueltiger Paketpfad')
    return p
def verify_payload():
    for item in read(ROOT/'manifest.json')['files']:
        p=contained(ROOT,item['path'])
        if not p.is_file() or p.stat().st_size!=item['size'] or sha(p)!=item['sha256']:raise ValueError('Paketdatei fehlt oder wurde veraendert: '+item['path'])
def game_info(folder):
    folder=Path(folder).resolve();exe=folder/'game_scarlett_master.exe'
    with exe.open('rb') as f:
        if f.read(2)!=b'MZ':raise ValueError('Keine gueltige Spiel-EXE')
        f.seek(0x3c);off=struct.unpack('<I',f.read(4))[0];f.seek(off);header=f.read(12)
    if header[:4]!=b'PE\0\0' or struct.unpack_from('<H',header,4)[0]!=0x8664 or struct.unpack_from('<I',header,8)[0]!=1794606036:raise ValueError('Dieses Paket benoetigt Spiel-Build 1.0.2.1 (1794606036)')
    shaders=folder/'shaders.rpf'
    for name in ('shaders.rpf','common.rpf','script.rpf','levels.rpf','textures.rpf'):
        p=folder/name
        if not p.is_file() or p.stat().st_size<16:raise ValueError(name+' fehlt oder ist unvollstaendig')
    return folder,exe,shaders
def hardware():
    exe=shutil.which('nvidia-smi')
    if not exe:
        p=Path(os.environ.get('WINDIR','C:/Windows'))/'System32/nvidia-smi.exe'
        if p.exists():exe=str(p)
    if not exe:raise RuntimeError('NVIDIA-Treiber mit nvidia-smi wurde nicht gefunden')
    result=subprocess.run([exe,'--query-gpu=name,memory.total,driver_version','--format=csv,noheader,nounits'],capture_output=True,text=True,timeout=20,creationflags=subprocess.CREATE_NO_WINDOW,check=True)
    gpu,mem,driver=[x.strip() for x in result.stdout.strip().splitlines()[0].split(',')]
    return dict(gpu=gpu,vram_mib=int(float(mem)),driver=driver,ram_mib=psutil.virtual_memory().total//2**20,cpu=os.environ.get('PROCESSOR_IDENTIFIER','unknown'))
def default_multiplier(gpu):return 6 if re.search(r'RTX\s*50\d\d',gpu,re.I) else 2 if re.search(r'RTX\s*40\d\d',gpu,re.I) else 1
def fg_settings(gpu,multiplier,experimental):
    if multiplier not in (1,2,3,4,6):raise ValueError('Ungueltige Frame-Generation-Stufe')
    native50=bool(re.search(r'RTX\s*50\d\d',gpu,re.I));native40=bool(re.search(r'RTX\s*40\d\d',gpu,re.I))
    mod=multiplier>1 and not native50 and (not native40 or multiplier>2)
    if mod and not experimental:raise ValueError('Mehrfach-FG auf dieser GPU benoetigt die ausdrueckliche experimentelle Freigabe')
    out={'VICTORY_FRAMEGEN':str(int(multiplier>1)),'VICTORY_FRAMEGEN_X':str(multiplier)}
    if mod:
        # The unlocker's dynamic mode steps 6x back down to 2x when the base rate dips.
        # Pin the selected multiplier for the whole run.
        cfg=ROOT/'optional'/'RTXMFG-Universal.json'
        write(cfg,{'followGame':False,'mode':'fixed','multiplier':multiplier})
        out.update(VICTORY_MFG_UNLOCKER='1',VICTORY_MFG_UNLOCKER_DLL=str(ROOT/'optional/MFGUnlocker.dll'),RTX_MFG_CONFIG_PATH=str(cfg))
    return out
def migrate_controls(text):
    values={}
    for line in text.splitlines():
        key=line.split('#',1)[0].partition('=')[0].strip()
        if key:values[key]=line.partition('=')[2].strip()
    broken=values.get('Sprint')=='Shift' and values.get('LS')=='Ctrl' and values.get('A')=='Enter' and values.get('X')=='Space' and values.get('B')=='R, Backspace'
    if not broken:return text
    # Shift was stored under a name the runtime never reads, so sprint did nothing.
    replace={'A':'Space, Enter','B':'Ctrl, Backspace','X':'R','LS':'Shift','VehicleRB':'','VehicleLB':'','VehicleX':'','VehicleA':'Space'}
    out=[]
    for line in text.splitlines():
        key=line.split('#',1)[0].partition('=')[0].strip()
        if key=='Sprint':continue
        if key in replace:out.append(key+' = '+replace[key] if replace[key] else key+' =')
        else:out.append(line)
    if 'VehicleA' not in values:out.append('VehicleA = Space')
    return '\n'.join(out)+'\n'
def environment(game,hw,session=None):
    env={k:v for k,v in os.environ.items() if not k.startswith(('VICTORY_','KPORT_','SHVI_'))}
    env.update(read(ROOT/'nvidia-profile.json'))
    cache_key=hashlib.sha256((read(ROOT/'manifest.json')['runtime_revision']+'|'+hw['gpu']+'|'+hw['driver']).encode()).hexdigest()[:20]
    env.update(VICTORY_GAME_DIR=str(game),VICTORY_CACHE_DIR=str(ROOT/'cache'/cache_key),VICTORY_ADAPTER=hw['gpu'],VICTORY_STREAMLINE_DIR=str(ROOT/'runtime/streamline'),VICTORY_STREAMLINE_LOG=str(session or ROOT/'diagnostics'),NO_COLOR='1')
    return env
@contextlib.contextmanager
def lock():
    import msvcrt
    with (ROOT/'launch.lock').open('a+b') as f:
        if not f.tell():f.write(b'0');f.flush()
        f.seek(0)
        try:msvcrt.locking(f.fileno(),msvcrt.LK_NBLCK,1)
        except OSError:raise RuntimeError('KPort bereitet bereits vor oder laeuft')
        yield
def fingerprint(game,hw):
    _,exe,shaders=game_info(game)
    return dict(build=1794606036,game=str(game),exe_size=exe.stat().st_size,shader_size=shaders.stat().st_size,shader_mtime=shaders.stat().st_mtime_ns,runtime=read(ROOT/'manifest.json')['runtime_revision'],gpu=hw['gpu'],driver=hw['driver'])
def prepare():
    with lock():
        if (ROOT/'cancel-preparation.flag').exists():raise RuntimeError('Shader-Vorbereitung abgebrochen')
        verify_payload();game,_,shaders=game_info(read(ROOT/'install.json')['game_dir']);hw=hardware();stamp=fingerprint(game,hw)
        for old in psutil.process_iter(['name']):
            if (old.info.get('name') or '').lower().startswith(('kport-nvidia','victory.exe','neptune.exe')):raise RuntimeError('Vor der Shader-Vorbereitung die laufende Spielinstanz schliessen')
        write(ROOT/'hardware.json',hw);state('Shader werden auf diesem PC vorbereitet ...',True,phase='preparing')
        ready=ROOT/'shader-ready.json'
        if ready.exists():os.replace(ready,ROOT/'shader-ready.previous.json')
        run=ROOT/'diagnostics'/dt.datetime.now().strftime('prepare-%Y%m%d-%H%M%S-%f');run.mkdir(parents=True)
        env=environment(game,hw,run)
        # shaders.rpf contains the embedded shader containers. Avoid scanning
        # all 200+ GB of assets during setup. Driver PSOs learn during gameplay.
        cmd=[str(ROOT/'runtime/KPort-NVIDIA.exe'),'preload',str(shaders),'--jobs','2']
        count=failed=None
        settled=False
        with (run/'preload.log').open('w',encoding='utf-8') as log:
            if (ROOT/'cancel-preparation.flag').exists():raise RuntimeError('Shader-Vorbereitung abgebrochen')
            p=subprocess.Popen(cmd,cwd=run,env=env,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,encoding='utf-8',errors='replace',creationflags=subprocess.CREATE_NO_WINDOW)
            write(ROOT/'worker.json',dict(pid=p.pid,exe=cmd[0],started=psutil.Process(p.pid).create_time(),kind='prepare'))
            if (ROOT/'cancel-preparation.flag').exists() and p.poll() is None:p.terminate()
            for line in p.stdout:
                log.write(line);log.flush()
                m=re.search(r'(\d+) shaders in the cache(?:, (\d+) do not translate)?',line)
                if not m:continue
                count=int(m[1]);failed=int(m[2]) if m[2] is not None else failed
                # Progress lines have no failure count. The summary is the finished
                # translation. Shaders that do not translate are listed and left out;
                # the pipeline warm after this line is not required to start.
                if m[2] is not None and count:
                    settled=True
                    if p.poll() is None:
                        try:p.terminate()
                        except OSError:pass
                state(f'{count:,} Shader uebersetzt'+(f'; {failed} ohne Uebersetzung' if failed is not None else ''),not settled,phase='ready' if settled else 'preparing',shaders=count,failed=failed)
            code=p.wait()
        if not settled or not count:raise RuntimeError('Shader-Vorbereitung fehlgeschlagen oder keine Shader gefunden; siehe Diagnose')
        receipt=dict(fingerprint=stamp,shaders=count,failed=failed or 0,complete=True,driver_pipelines_complete=False,log=str(run/'preload.log'))
        write(ROOT/'shader-ready.json',receipt)
        if not (ROOT/'selection.json').exists():write(ROOT/'selection.json',dict(profile='nvidia',trainer=True,keyboard=True,multiplier=default_multiplier(hw['gpu']),experimental_mfg=False))
        state(f'{count:,} Shader uebersetzt. {failed or 0} ohne Uebersetzung; das Spiel kann starten. Weitere Pipelines entstehen beim Spielen.',False,phase='ready',shaders=count,failed=failed or 0)
def install_mods(game):
    target=game/'shvi';target.mkdir(exist_ok=True)
    backup=ROOT/'backups'/dt.datetime.now().strftime('%Y%m%d-%H%M%S-%f')
    for src in (ROOT/'mods').rglob('*'):
        if not src.is_file():continue
        rel=src.relative_to(ROOT/'mods');out=contained(target,rel)
        if out.exists() and sha(out)==sha(src):continue
        if out.exists():
            saved=backup/rel;saved.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(out,saved)
        out.parent.mkdir(parents=True,exist_ok=True);temp=out.with_suffix(out.suffix+'.kport-next');shutil.copy2(src,temp);os.replace(temp,out)
    # Never execute leftover debug commands or automatic cheats in a fresh story.
    for name in ('trainer_cmd.txt','trainer_autorun.txt'):
        old=target/name
        if old.exists():backup.mkdir(parents=True,exist_ok=True);shutil.copy2(old,backup/name);old.unlink()
    (target/'trainer_autorun.txt').write_text('# No automatic gameplay changes.\n',encoding='utf-8')
def start():
    with lock():
        verify_payload();game,exe,_=game_info(read(ROOT/'install.json')['game_dir']);hw=hardware()
        if not (ROOT/'shader-ready.json').exists() or read(ROOT/'shader-ready.json')['fingerprint']!=fingerprint(game,hw):raise RuntimeError('Shader fuer diesen PC zuerst im Setup vorbereiten')
        selection=read(ROOT/'selection.json');multi=int(selection.get('multiplier',default_multiplier(hw['gpu'])))
        fg=fg_settings(hw['gpu'],multi,bool(selection.get('experimental_mfg',False)))
        own=(ROOT/'runtime/KPort-NVIDIA.exe').resolve()
        for p in psutil.process_iter(['pid','exe','name']):
            if (p.info.get('name') or '').lower().startswith(('kport-nvidia','victory.exe','neptune.exe')) or (p.info.get('exe') and Path(p.info['exe']).resolve()==own):raise RuntimeError('Eine Spielinstanz laeuft bereits; erst schliessen')
        run=ROOT/'sessions'/dt.datetime.now().strftime('%Y%m%d-%H%M%S-%f');run.mkdir(parents=True)
        data=ROOT/'userdata/story';data.mkdir(parents=True,exist_ok=True)
        config=ROOT/'pc-controls-v2.ini'
        if not config.exists():shutil.copy2(ROOT/'pc-controls-default-v2.ini',config)
        migrated=migrate_controls(config.read_text(encoding='utf-8-sig'))
        if migrated!=config.read_text(encoding='utf-8-sig'):
            tmp=config.with_suffix('.next');tmp.write_text(migrated,encoding='utf-8');os.replace(tmp,config)
        lines=config.read_text(encoding='utf-8-sig').splitlines();keyboard=bool(selection.get('keyboard',True));found=False
        for i,line in enumerate(lines):
            if line.partition('=')[0].strip()=='Enabled':lines[i]='Enabled = '+str(int(keyboard));found=True
        if not found:lines.append('Enabled = '+str(int(keyboard)))
        tmp=config.with_suffix('.next');tmp.write_text('\n'.join(lines)+'\n',encoding='utf-8');os.replace(tmp,config)
        input_state=run/'input-state.ini';input_state.write_text('MenuOpen = 0\nVehicleMode = 0\n',encoding='utf-8')
        trainer=bool(selection.get('trainer',True));env=environment(game,hw,run);env.update(fg)
        env.update(VICTORY_DATA_DIR=str(data),KPORT_PLAIN_TEST_SAVES='1',VICTORY_ONE_PAD='1',VICTORY_MNK=str(int(keyboard)),VICTORY_MNK_BINDINGS=str(config),KPORT_INPUT_STATE=str(input_state),KPORT_INPUT_READY=str(run/'world-ready.flag'),KPORT_INPUT_HINT=str(run/'input-mode.txt'),VICTORY_MOUSE_CAPTURE='0',VICTORY_IME_ENGLISH='0',KPORT_TRAINER_ENABLED=str(int(trainer)))
        if trainer or keyboard:install_mods(game);env['KPORT_LOAD_DLLS']=str(game/'shvi/shvi_core.dll')
        cmd=[str(own),'run',str(exe),'--execute','--console','series-s']
        with (run/'stdout.log').open('wb') as out,(run/'stderr.log').open('wb') as err:
            p=subprocess.Popen(cmd,cwd=run,env=env,stdout=out,stderr=err,stdin=subprocess.DEVNULL,creationflags=subprocess.CREATE_NO_WINDOW)
        write(ROOT/'worker.json',dict(pid=p.pid,exe=str(own),started=psutil.Process(p.pid).create_time(),kind='game'))
        metadata=dict(pid=p.pid,command=cmd,hardware=hw,settings={k:v for k,v in env.items() if k.startswith(('VICTORY_','KPORT_'))},gameplay_cheats_default=False,wardrobe_visual_verified=False,rt_enabled=False,render_fps_distinct_from_generated=True)
        write(run/'metadata.json',metadata);state('Story startet: Enter / Linksklick bestaetigt, Esc geht zurueck.',True,phase='game',pid=p.pid)
        pending='';last=0
        with (run/'stderr.log').open(encoding='utf-8',errors='replace') as log,(run/'memory.csv').open('w',encoding='utf-8') as mem:
            mem.write('utc,rss_mib,private_mib,free_ram_mib\n')
            while p.poll() is None:
                chunk=log.read();rows=(pending+chunk).split('\n');pending=rows.pop()
                for line in rows:
                    m=re.search(r'\), ([0-9.]+) draws/frame',line)
                    if m and float(m[1])>=950 and not (run/'world-ready.flag').exists():(run/'world-ready.flag').write_text('ready\n')
                if time.monotonic()-last>=5:
                    try:
                        info=psutil.Process(p.pid).memory_info();mem.write(f'{dt.datetime.now(dt.timezone.utc).isoformat()},{info.rss/2**20:.1f},{info.private/2**20:.1f},{psutil.virtual_memory().available/2**20:.1f}\n');mem.flush()
                    except psutil.NoSuchProcess:break
                    last=time.monotonic()
                time.sleep(.2)
        metadata['exit_code']=p.wait();write(run/'metadata.json',metadata)
        for name in ('shvi.log','kport-wardrobe.log'):
            src=game/'shvi'/name
            if src.exists():shutil.copy2(src,run/name)
        state('Spiel beendet; Spielstand und Diagnose gespeichert.',False,phase='idle',exit_code=metadata['exit_code'])
def cancel_prepare():
    (ROOT/'cancel-preparation.flag').write_text('cancelled\n',encoding='utf-8')
    if not (ROOT/'worker.json').exists():return
    job=read(ROOT/'worker.json')
    if job.get('kind')!='prepare' or Path(job['exe']).resolve()!=(ROOT/'runtime/KPort-NVIDIA.exe').resolve():return
    try:
        p=psutil.Process(job['pid'])
        if Path(p.exe()).resolve()==Path(job['exe']).resolve() and abs(p.create_time()-job['started'])<.1:p.terminate()
    except (psutil.NoSuchProcess,psutil.AccessDenied):return
def main():
    parser=argparse.ArgumentParser();parser.add_argument('--prepare',action='store_true');parser.add_argument('--cancel-prepare',action='store_true');parser.add_argument('--start',action='store_true');parser.add_argument('--check',action='store_true');args=parser.parse_args()
    try:
        if args.check:verify_payload();return 0
        if args.cancel_prepare:cancel_prepare()
        elif args.prepare:prepare()
        elif args.start:start()
        else:parser.error('Aktion fehlt')
        return 0
    except Exception as e:
        (ROOT/'last-error.log').write_text(traceback.format_exc(),encoding='utf-8');state(str(e),False,phase='error');return 1
if __name__=='__main__':sys.exit(main())
