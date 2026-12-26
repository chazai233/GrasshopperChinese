import json
from pathlib import Path
root = Path(__file__).resolve().parents[1]
catalog = json.loads((root / 'docs/native-catalog.json').read_text(encoding='utf-8-sig'))
tools = catalog['tools']
names = {(r.get('category', ''), r['name']) for r in json.loads((root / 'Languages/zh-CN.json').read_text(encoding='utf-8'))}
descriptions = {r['name'] for r in json.loads((root / 'Languages/tool-text.zh-CN.json').read_text(encoding='utf-8'))}
missing = [f"{t['category']}/{t['name']}" for t in tools if (t['category'], t['name']) not in names or (t['description'] and t['description'] not in descriptions)]
assert not missing, missing
failures = [f['type'] for f in catalog['failures']]
report = {'scope': 'Component names and descriptions from the exported native catalog; not parameter tooltips or GUI coverage', 'records': len(tools), 'missing_names_or_descriptions': missing, 'export_failures': failures, 'note': 'Exported outside Rhino; the listed component types could not be instantiated and are not checked here.'}
(root / 'docs/coverage.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
print(json.dumps({'records': len(tools), 'missing': len(missing), 'export_failures': len(failures)}))
