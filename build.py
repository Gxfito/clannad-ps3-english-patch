"""Local build on 64-bit Windows. Supply the original 1.1 archive."""
from pathlib import Path
from hashlib import sha256
from zipfile import ZipFile
import subprocess, os, sys, zlib
archive=Path(sys.argv[1]).resolve()
os.chdir(Path(__file__).resolve().parent)
Path('build').mkdir(exist_ok=True)
with ZipFile(archive) as z:
    raw=z.read('CLANNAD_PS3_English_Patch.exe')
if sha256(raw).hexdigest()!='cd377ff5a16b4e821e16710b325ce4b62e0a831fc57789ed237c87a19bd82067':
    raise ValueError('Expected the verified CLANNAD English Patch 1.1 build.')
Path('build/translation.dat').write_bytes(zlib.compress(raw,9)[2:-4])
csc=Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
flags=[str(csc),'/nologo','/optimize+','/platform:x64','/r:System.Windows.Forms.dll','/r:System.Drawing.dll']
dest='CLANNAD_English_Patcher_1.0.exe'
subprocess.run(flags+['/target:winexe','/out:'+dest,'/win32icon:Dango.ico','/resource:PIC1.png,scene','/resource:ICON0.png,logo',r'/resource:build\translation.dat,translation','Patch.cs','Window.cs','Catalog.cs'],check=True)
if '--test' in sys.argv:
    subprocess.run(flags+['/target:exe','/out:Tests.exe','/r:'+dest,'Tests.cs'],check=True)
result=Path(dest)
result.with_suffix('.sha256').write_text(sha256(result.read_bytes()).hexdigest()+'  '+dest+'\n')
print(dest,result.stat().st_size)
