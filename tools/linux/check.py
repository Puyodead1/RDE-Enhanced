"""Run isolated validation. The optional installed image is only an offline comparator."""
from pathlib import Path
import argparse, json, os, subprocess, struct, hashlib

ap = argparse.ArgumentParser(description=__doc__)
for arg in ['bin','tools','prefix','wine','out','image']:
    ap.add_argument('--'+arg,type=Path,required=arg!='image')
a = ap.parse_args()
b, d, out, prefix, wine = [p.resolve() for p in (a.bin,a.tools,a.out,a.prefix,a.wine)]
if out.exists() or (prefix/'drive_c/game').exists():
    ap.error("use a fresh results directory and a dedicated diagnostic prefix")
out.mkdir(parents=True)
env = {**os.environ,'WINEPREFIX':str(prefix),'WINEDLLOVERRIDES':'mscoree,mshtml=',
       'WINEDEBUG':'-all','DOTNET_CLI_HOME':str(out/'cli'),'DOTNET_CLI_TELEMETRY_OPTOUT':'1'}
report = {}
def check(case, args, expected, cwd=None):
    work=out/case
    work.mkdir()
    p = subprocess.run(args,cwd=cwd or work,env=env,capture_output=True,timeout=90)
    log = (p.stdout+p.stderr).decode(errors='replace')
    (work/'output.log').write_text(log)
    report[case] = dict(exit_code=p.returncode,expected=expected,
        status=('INCONCLUSIVE' if expected is None else 'PASS' if p.returncode==expected else 'FAIL'),
        checks=log.count('PASS '))
    print(case,report[case],flush=True)

# This host loads the ASI next to its own copy, never in the game.
import shutil
probe = out/'host'
probe.mkdir()
for item in ['probe.exe','RDE_Auxiliary.asi']:
    shutil.copy2(b/item,probe/item)
check('load',[wine,'probe.exe'],0,probe)
check('lifecycle',[wine,b/'lifecycle.exe'],0)
check('managed',[d/'dotnet/dotnet',b/'ManagedProbe.dll',d/'shvdne/ScriptHookVDotNet3.dll',
                 d/'easyhook/lib/net40/EasyHook.dll',d/'shvdne/ScriptHookVDotNet.asi'],0,b)
for name in ['tiny','bad-header','bad-raw','bad-rva']:
    content = bytearray((b/'probe.exe').read_bytes())
    nt = struct.unpack_from('<I',content,0x3c)[0]
    section = nt+24+struct.unpack_from('<H',content,nt+20)[0]
    if name=='tiny':content=content[:20]
    else:struct.pack_into('<I',content,{'bad-header':0x3c,'bad-raw':section+20,'bad-rva':section+12}[name],0x7fffffff)
    fixture = out/(name+'.bin')
    fixture.write_bytes(content)
    check(name,[wine,b/'sitetest.exe','Z:'+str(fixture).replace('/',chr(92))],2)
    fixture.unlink()
if a.image:
    image=a.image.resolve()
    before=hashlib.sha256(image.read_bytes()).hexdigest()
    check('on-disk',[wine,b/'sitetest.exe','Z:'+str(image).replace('/',chr(92))],None)
    assert before==hashlib.sha256(image.read_bytes()).hexdigest()
    report['on-disk']['sha256']=before
(out/'checks.json').write_text(json.dumps(report,indent=2)+'\n')
if any(r['status']=='FAIL' for r in report.values()):raise SystemExit(1)
