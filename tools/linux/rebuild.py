"""Normalize compilation paths with read-only inputs, compare two clean builds."""
from pathlib import Path
import argparse, json, subprocess

repo = Path(__file__).resolve().parents[2]
ap = argparse.ArgumentParser(description=__doc__)
ap.add_argument('--tools', type=Path, required=True)
ap.add_argument('--out', type=Path, required=True)
a = ap.parse_args()
d, results = a.tools.resolve(), a.out.resolve()
if results.exists() or results.is_relative_to(repo):
    ap.error("choose a new output directory outside the checkout")
results.mkdir(parents=True)
for name in ['first','second']:
    dest = results/name
    dest.mkdir()
    subprocess.run(['bwrap','--unshare-net','--die-with-parent','--ro-bind','/','/',
                    '--dev','/dev','--proc','/proc','--tmpfs','/tmp',
                    '--ro-bind',repo,'/tmp/src','--ro-bind',d,'/tmp/deps','--bind',dest,'/tmp/artifacts',
                    '--chdir','/tmp/src','--','/usr/bin/python3','tools/linux/build.py',
                    '--tools','/tmp/deps','--out','/tmp/artifacts/bin'],check=True)
first,second = [json.loads((results/name/'bin/manifest.json').read_text())['sha256']
                for name in ['first','second']]
comparison = {p: first.get(p)==second.get(p) for p in sorted(first.keys()|second.keys())}
(results/'match.json').write_text(json.dumps(comparison,indent=2)+'\n')
print(comparison)
if not all(comparison.values()):
    raise SystemExit(1)
