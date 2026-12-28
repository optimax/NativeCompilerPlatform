#!/usr/bin/env python3
"""Roslyn M0 inventory. Standard library only; runs on a local pinned checkout."""
import argparse, collections, hashlib, json, pathlib, re, subprocess, xml.etree.ElementTree as ET

ROOTS = ["src/Compilers/Core/Portable", "src/Compilers/CSharp/Portable"]
CS_USING = re.compile(r'^\s*(?:global\s+)?using\s+(?:static\s+)?(?:(\w+)\s*=\s*)?([\w.]+)\s*;', re.M)
API_PATTERNS = {
    "reflection": r"\b(?:System\.Reflection|Assembly\.Load|GetType\()",
    "threading": r"\b(?:Interlocked|Monitor|Thread|CancellationToken|Task<|Task\.)",
    "filesystem": r"\b(?:File\.|Directory\.|FileStream|Path\.)",
    "immutable": r"\b(?:ImmutableArray|ImmutableDictionary|ImmutableHashSet|ImmutableList)\b",
    "metadata": r"\b(?:MetadataReader|PEReader|System\.Reflection\.Metadata)\b",
    "linq": r"\b(?:System\.Linq|\.Select\(|\.Where\(|\.ToImmutableArray\()",
    "unsafe": r"\bunsafe\b|\bfixed\s*\("
}

def run_git(repo, *args):
    p=subprocess.run(['git','-C',str(repo),*args],capture_output=True,text=True)
    if p.returncode: raise RuntimeError(p.stderr.strip() or 'git command failed')
    return p.stdout.strip()

def parse_xml(path):
    try: return ET.parse(path).getroot()
    except ET.ParseError: return None

def node_tag(node): return node.tag.rsplit('}',1)[-1]

def inventory(repo):
    rev=run_git(repo,'rev-parse','HEAD'); dirty=bool(run_git(repo,'status','--porcelain'))
    result={'repository':str(repo),'revision':rev,'dirty':dirty,'targets':ROOTS,
            'project_files':[],'package_references':[],'project_references':[],
            'imports':[],'generated_inputs':[], 'external_dependencies':[],
            'source_count':0,'source_bytes':0,'namespaces':{},'api_indicators':{},
            'missing_paths':[],'notes':[]}
    namespaces=collections.Counter(); indicators=collections.Counter(); examples=collections.defaultdict(list)
    source_paths=set()
    for target in ROOTS:
        root=repo/target
        if not root.exists(): result['missing_paths'].append(target); continue
        for path in root.rglob('*.cs'):
            source_paths.add(path)
            try: s=path.read_text(encoding='utf-8-sig')
            except UnicodeError: continue
            result['source_bytes']+=path.stat().st_size
            for alias,ns in CS_USING.findall(s):
                if not alias: namespaces[ns]+=1
            for label,regex in API_PATTERNS.items():
                count=len(re.findall(regex,s))
                if count: indicators[label]+=count; examples[label].append(str(path.relative_to(repo)))
        for p in root.rglob('*'):
            if p.suffix not in {'.csproj','.projitems','.props','.targets'}: continue
            result['project_files'].append(str(p.relative_to(repo)))
            xml=parse_xml(p)
            if xml is None: continue
            for elem in xml.iter():
                tag=node_tag(elem); value=elem.attrib.get('Include','') or elem.attrib.get('Update','') or elem.attrib.get('Project','')
                if tag=='PackageReference': result['package_references'].append({'project':str(p.relative_to(repo)),'name':value,'version':elem.attrib.get('Version'),'condition':elem.attrib.get('Condition')})
                elif tag=='ProjectReference': result['project_references'].append({'project':str(p.relative_to(repo)),'path':value})
                elif tag=='Import': result['imports'].append({'project':str(p.relative_to(repo)),'path':value,'condition':elem.attrib.get('Condition')})
                elif tag in ('AdditionalFiles','None') and value.endswith(('.xml','.xsd','.g4')): result['generated_inputs'].append({'project':str(p.relative_to(repo)),'path':value})
    result['source_count']=len(source_paths)
    result['namespaces']=dict(namespaces.most_common())
    result['api_indicators']={k:{'occurrences':v,'example_files':examples[k][:12]} for k,v in indicators.most_common()}
    result['notes']=['Source counts are directory census, NOT closed transitive compilation graph.', 'MSBuild conditions, Directory.Build.*, imported projitems, generated sources, global package versions and SDK implicit references require evaluated MSBuild graph.', 'Regex API indicators are leads for manual review, not confirmed hard dependencies.']
    return result

def report(data):
    rows=['# Roslyn M0 — source inventory', '',f"- Revision: `{data['revision']}`",f"- Checkout dirty: `{data['dirty']}`",f"- C# source files inside selected directories: **{data['source_count']}**",'- Scope: source census and static MSBuild references; not an evaluated build graph','', '## Package references (literal project XML)', '', '| Project | Package | Condition |','|---|---|---|']
    for item in data['package_references']: rows.append(f"| `{item['project']}` | `{item['name']}` | `{item['condition'] or 'unconditional'}` |")
    rows+=['','## Shared MSBuild imports','','| Project | Imported path |','|---|---|']
    for item in data['imports']: rows.append(f"| `{item['project']}` | `{item['path']}` |")
    rows+=['','## Generated definitions','','| Project | Input |','|---|---|']
    for item in data['generated_inputs']: rows.append(f"| `{item['project']}` | `{item['path']}` |")
    rows+=['','## Source API indicators','','| Category | Occurrences (approximate) |','|---|---:|']
    for k,v in data['api_indicators'].items(): rows.append(f"| {k} | {v['occurrences']} |")
    rows+=['','## Limitations and follow-up'] + ['- '+x for x in data['notes']]
    return '\n'.join(rows)+'\n'

def main():
    ap=argparse.ArgumentParser(); ap.add_argument('--repo',type=pathlib.Path,required=True);ap.add_argument('--out',type=pathlib.Path,default=pathlib.Path('reports'));ap.add_argument('--require-clean',action='store_true');ap.add_argument('--expected-revision',help='40-digit SHA pinned in manifest')
    a=ap.parse_args(); repo=a.repo.resolve(); data=inventory(repo)
    if a.require_clean and data['dirty']: ap.error('checkout has uncommitted changes')
    if a.expected_revision and data['revision']!=a.expected_revision: ap.error('revision mismatch')
    a.out.mkdir(parents=True,exist_ok=True);(a.out/'inventory.json').write_text(json.dumps(data,indent=2)+'\n');(a.out/'inventory.md').write_text(report(data));print('Recorded',data['revision'],'to',a.out)
if __name__=='__main__': main()
