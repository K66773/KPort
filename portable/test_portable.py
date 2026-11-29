# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 66773
from pathlib import Path
import importlib.util,json,tempfile,struct,types,hashlib
from unittest.mock import patch

spec=importlib.util.spec_from_file_location('portable',Path(__file__).with_name('backend.py'));b=importlib.util.module_from_spec(spec);spec.loader.exec_module(b)
checks=0
def check(x):
 global checks
 assert x;checks+=1
hw=dict(gpu='NVIDIA GeForce RTX 4060',vram_mib=8192,driver='617.42',ram_mib=32768,cpu='i5-14400F')
with tempfile.TemporaryDirectory(prefix='KPort relocate spaces-') as tmp:
 root=Path(tmp)/'installation';game=Path(tmp)/'owned game';root.mkdir();game.mkdir();(root/'runtime').mkdir();(root/'mods/plugins').mkdir(parents=True)
 fixture=bytearray(1024);fixture[:2]=b'MZ';struct.pack_into('<I',fixture,0x3c,0x80);fixture[0x80:0x84]=b'PE\0\0';struct.pack_into('<H',fixture,0x84,0x8664);struct.pack_into('<I',fixture,0x88,1794606036)
 (game/'game_scarlett_master.exe').write_bytes(fixture)
 for n in ('shaders.rpf','common.rpf','script.rpf','levels.rpf','textures.rpf'):(game/n).write_bytes(b'fake-fixture-data-never-game-content')
 (root/'runtime/KPort-NVIDIA.exe').write_bytes(b'fake-runtime-never-executed')
 (root/'nvidia-profile.json').write_text('{}');(root/'install.json').write_text(json.dumps({'game_dir':str(game)}));(root/'pc-controls-default-v2.ini').write_text('Enabled = 1\nCustomKey = Z\n')
 (root/'mods/plugins/trainer.asi').write_bytes(b'test plugin')
 (root/'manifest.json').write_text(json.dumps({'runtime_revision':'test','files':[dict(path='runtime/KPort-NVIDIA.exe',size=26,sha256=b.sha(root/'runtime/KPort-NVIDIA.exe'))]}))
 # Compute the fixture length rather than mirroring a literal assumption.
 m=json.loads((root/'manifest.json').read_text());m['files'][0]['size']=(root/'runtime/KPort-NVIDIA.exe').stat().st_size;(root/'manifest.json').write_text(json.dumps(m))
 class ProcessInfo:
  def create_time(self):return 10
  def memory_info(self):return types.SimpleNamespace(rss=100,private=200)
 class Child:
  pid=12345
  def __init__(self,cmd,**kw):self.cmd=cmd;self.stdout=iter(['123 shaders in the cache, 2 do not translate, 1 s\n']);self.kw=kw
  def wait(self):return 0
  def poll(self):return 0
 with patch.object(b,'ROOT',root),patch.object(b,'hardware',return_value=hw),patch.object(b.psutil,'process_iter',return_value=[]),patch.object(b.psutil,'Process',return_value=ProcessInfo()),patch.object(b.subprocess,'Popen',Child):
  b.verify_payload();check(b.game_info(game)[0]==game)
  check(b.default_multiplier(hw['gpu'])==2);check(b.default_multiplier('RTX 5070 Ti')==6);check(b.default_multiplier('RTX 3060')==1)
  check('VICTORY_MFG_UNLOCKER' not in b.fg_settings(hw['gpu'],2,False))
  try:b.fg_settings(hw['gpu'],6,False);raise AssertionError('unsafe FG default')
  except ValueError:checks+=1
  check(b.fg_settings(hw['gpu'],6,True)['VICTORY_MFG_UNLOCKER']=='1')
  check('VICTORY_MFG_UNLOCKER' not in b.fg_settings('RTX 5070 Ti',6,False))
  try:b.contained(root,'../escape');raise AssertionError('traversal')
  except ValueError:checks+=1
  b.prepare();receipt=b.read(root/'shader-ready.json');check(receipt['shaders']==123 and receipt['failed']==2 and receipt['complete']);check(not receipt['driver_pipelines_complete'])
  check(b.read(root/'selection.json')['multiplier']==2)
  (root/'userdata/story').mkdir(parents=True);save=root/'userdata/story/keep-save';save.write_bytes(b'keep existing progress')
  (game/'shvi').mkdir();(game/'shvi/trainer_cmd.txt').write_text('player.god on');(game/'shvi/trainer_autorun.txt').write_text('0 player.god on')
  (game/'shvi/plugins').mkdir();(game/'shvi/plugins/trainer.asi').write_bytes(b'previous plugin')
  b.start();check(save.read_bytes()==b'keep existing progress');check(not (game/'shvi/trainer_cmd.txt').exists());check('player.god' not in (game/'shvi/trainer_autorun.txt').read_text())
  check(any(x.read_bytes()==b'previous plugin' for x in (root/'backups').rglob('trainer.asi')))
  session=next((root/'sessions').iterdir());meta=b.read(session/'metadata.json');env=meta['settings']
  check(meta['command'][1]=='run' and 'series-s' in meta['command']);check(env['VICTORY_DATA_DIR']==str(root/'userdata/story'))
  check(env['VICTORY_FRAMEGEN_X']=='2' and env['VICTORY_MNK']=='1' and env['KPORT_TRAINER_ENABLED']=='1')
  check(env['KPORT_LOAD_DLLS']==str(game/'shvi/shvi_core.dll'));check(not meta['gameplay_cheats_default'] and not meta['wardrobe_visual_verified'])
  check('CustomKey = Z' in (root/'pc-controls-v2.ini').read_text());check(not (session/'world-ready.flag').exists())
  check(b.read(root/'state.json')['phase']=='idle')
  class Zero(Child):
   def __init__(self,*a,**kw):super().__init__(*a,**kw);self.stdout=iter(['0 shaders in the cache, 0 do not translate, 0 s\n'])
  with patch.object(b.subprocess,'Popen',Zero):
   try:b.prepare();raise AssertionError('zero accepted')
   except RuntimeError:checks+=1
  check(not (root/'shader-ready.json').exists())
  class Warm(Child):
   def __init__(self,*a,**kw):super().__init__(*a,**kw);self.stopped=False
   def poll(self):return None if not self.stopped else 1
   def terminate(self):self.stopped=True
   def wait(self):return 1
  with patch.object(b.subprocess,'Popen',Warm):
   b.prepare();receipt=b.read(root/'shader-ready.json');check(receipt['shaders']==123 and receipt['failed']==2 and receipt['complete'])
  # Cancellation never targets a game or an unrelated/reused process ID.
  killed=[]
  class CancelProcess:
   def exe(self):return str(root/'runtime/KPort-NVIDIA.exe')
   def create_time(self):return 10
   def terminate(self):killed.append(True)
  job=dict(pid=12345,exe=str(root/'runtime/KPort-NVIDIA.exe'),started=10,kind='game')
  b.write(root/'worker.json',job)
  with patch.object(b.psutil,'Process',return_value=CancelProcess()):b.cancel_prepare()
  check(not killed)
  job['kind']='prepare';job['started']=20;b.write(root/'worker.json',job)
  with patch.object(b.psutil,'Process',return_value=CancelProcess()):b.cancel_prepare()
  check(not killed)
  job['started']=10;b.write(root/'worker.json',job)
  with patch.object(b.psutil,'Process',return_value=CancelProcess()):b.cancel_prepare()
  check(len(killed)==1)
  check((root/'cancel-preparation.flag').exists())
  (root/'runtime/KPort-NVIDIA.exe').write_bytes(b'tampered')
  try:b.verify_payload();raise AssertionError('tamper accepted')
  except ValueError:checks+=1
check(b.migrate_controls('Enabled = 1\nCustomKey = Z\n').count('CustomKey = Z')==1)
old='Sprint = Shift\nA = Enter\nB = R, Backspace\nX = Space\nLS = Ctrl\nVehicleRB = Space\n'
fixed=b.migrate_controls(old)
check('Sprint' not in fixed and 'LS = Shift' in fixed and 'A = Space, Enter' in fixed and 'X = R' in fixed and 'VehicleA = Space' in fixed)
print('Portable:',checks,'checks passed; mocked runtime only; no game started')
