"""Cross-build only. Never deploys, edits a prefix, or executes a game."""
from pathlib import Path
import argparse, hashlib, json, os, re, subprocess

repo = Path(__file__).resolve().parents[2]
src = repo / 'RDE_Auxiliary/src'
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--tools', type=Path, required=True)
parser.add_argument('--out', type=Path, required=True)
a = parser.parse_args()
d, out = a.tools.resolve(), a.out.resolve()
if out.exists() or out.is_relative_to(repo):
    parser.error('choose a new directory outside the checkout')
out.mkdir(parents=True)
os.chdir(out)
env = dict(os.environ, DOTNET_CLI_HOME=str(out/'cli'), DOTNET_CLI_TELEMETRY_OPTOUT='1',
           DOTNET_NOLOGO='1', SOURCE_DATE_EPOCH='0')
binpath = d/'mingw/bin'
cxx = binpath/'x86_64-w64-mingw32-clang++'
dotnet = d/'dotnet/dotnet'
csc = d/'dotnet/sdk/10.0.405/Roslyn/bincore/csc.dll'
shv = d/'shvdne/ScriptHookVDotNet3.dll'
easy = d/'easyhook/lib/net40/EasyHook.dll'
ref = d/'net48/build/.NETFramework/v4.8'

def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()

def run(name, args):
    with open('commands.jsonl', 'a') as f:
        print(json.dumps([str(x) for x in args]), file=f)
    result = subprocess.run(args,env=env,text=True,capture_output=True)
    log = result.stdout + result.stderr
    Path(name+'.log').write_text(log)
    if result.returncode:
        print(log[:3000],flush=True)
        raise SystemExit(f'{name} failed ({result.returncode})')
    return log

if digest(shv) != '1e4d0bc4d34d05a6038fc87eede492d3dc4265522de473ec19cdf6746b5b0e48' or digest(easy) != '3f6df47a655908cc3f91aebd4a93667a6fe1a96968c50a8c1bfee1e5a120f87f':
    raise SystemExit('Reference assembly hash mismatch')
info = {'clang':run('clang',[cxx,'--version']).splitlines()[0],
        'sdk':run('dotnet',[dotnet,'--version']).strip(),
        'references': {p.name:digest(p) for p in (shv,easy)}}
run('assembly',[binpath/'llvm-ml','-m64','/c','/Fo','stubs.obj',src/'stubs_enh.asm'])
base = [cxx,'-std=c++17','-O2','-g','-gcodeview','-I',src,
        '-ffile-prefix-map='+str(repo)+'=rde','-ffile-prefix-map='+str(out)+'=build']
objects = ['stubs.obj']
for p in sorted(src.glob('*.cpp')):
    run(p.stem,base+['-c',p,'-o',p.stem+'.obj'])
    objects.append(p.stem+'.obj')
Path('exports.def').write_text('EXPORTS\nOncePerUiTick\n')
def link(name, args):
    run(name,base+['-static','-Wl,--no-insert-timestamp','-Wl,--pdb='+Path(name).stem+'.pdb',
                   '-o',name]+args)
link('RDE_Auxiliary.asi',['-shared',*objects,'exports.def','-lpsapi'])
for test in [src.parent/'tests/sitetest/sitetest.cpp',repo/'tools/linux/probe.cpp',repo/'tools/linux/lifecycle.cpp']:
    run(test.stem,base+['-c',test,'-o',test.stem+'.obj'])
link('sitetest.exe',['-municode','sitetest.obj',*objects,'-lpsapi'])
link('probe.exe',['probe.obj'])
link('lifecycle.exe',['lifecycle.obj'])
pe = run('exports',[binpath/'llvm-readobj','--file-headers','--coff-exports','--coff-imports','RDE_Auxiliary.asi'])
exports = set(re.findall(r'Export \{[^}]*?Name: (\S+)',pe))
imports = sorted(set(re.findall(r'Import \{[^}]*?Name: (\S+)',pe)))
required = {'OncePerUiTick'}
for p in (repo/'SixStarResponse/src').rglob('*.cs'):
    required.update(re.findall(r'\[DllImport\("RDE_Auxiliary\.asi"\)\]\s*(?:\[return:[^\]]+\]\s*)?[\w *]+?extern [\w *]+? (\w+)\(',p.read_text()))
info.update(exports=sorted(exports),imports=imports,required=sorted(required),missing=sorted(required-exports))
print('ABI exports',len(exports),'required',len(required),'missing',info['missing'],flush=True)
if len(required)<30 or required-exports or 'IMAGE_FILE_MACHINE_AMD64' not in pe:
    raise SystemExit('PE export check failed')
refs = 'mscorlib System System.Core System.Xml System.Xml.Linq System.Drawing System.Windows.Forms System.Data Microsoft.CSharp System.Runtime.Serialization System.Numerics'
common = [dotnet,csc,'/nologo','/noconfig','/nostdlib+','/langversion:14','/optimize+','/unsafe+',
          '/platform:x64','/deterministic+','/debug:portable','/pathmap:'+str(repo)+'=/rde']
for project in ['SixStarResponse','LiveryChanger']:
    deps = [ref/(lib+'.dll') for lib in refs.split()]+[shv]
    if project == 'SixStarResponse':
        deps.append(easy)
    output = run(project,common+['/target:library','/out:'+project+'.dll']+
                 ['/reference:'+str(p) for p in deps]+sorted((repo/project/'src').rglob('*.cs')))
    info[project+'_warnings'] = re.findall(r'warning (CS\d+)',output)
netref = next((d/'dotnet/packs/Microsoft.NETCore.App.Ref').glob('*/ref/net10.0'))
run('ManagedProbe', common+['/out:ManagedProbe.dll']+
    ['/r:'+str(p) for p in sorted(netref.glob('*.dll'))]+[repo/'tools/linux/ManagedProbe.cs'])
Path('ManagedProbe.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':
    {'tfm':'net10.0','framework':{'name':'Microsoft.NETCore.App','version':'10.0.0'}}}))
info['sha256'] = {p.name:digest(p) for p in sorted(out.iterdir()) if p.suffix in {'.exe','.asi','.dll','.pdb'}}
Path('manifest.json').write_text(json.dumps(info,indent=2)+'\n')
print('BUILD COMPLETE',list(info['sha256']),flush=True)
