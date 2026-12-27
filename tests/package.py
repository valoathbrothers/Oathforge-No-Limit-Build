"""Build a reproducible local mod-manager archive from an explicit file list."""
from hashlib import sha256
from io import BytesIO
import json
from pathlib import Path
from struct import unpack
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED

root = Path(__file__).resolve().parents[1]
files = {
    'manifest.json': root / 'manifest.json',
    'README.md': root / 'THUNDERSTORE.md',
    'CHANGELOG.md': root / 'CHANGELOG.md',
    'icon.png': root / 'art' / 'icon.png',
    'BepInEx/plugins/OathforgeNoLimitBuild.dll': root / 'build' / 'OathforgeNoLimitBuild.dll',
}
manifest = json.loads(files['manifest.json'].read_bytes())
if manifest['name'] != 'Oathforge_No_Limit_Build' or manifest['website_url'] != 'https://github.com/valoathbrothers/Oathforge-No-Limit-Build':
    raise ValueError('Unexpected package name or source URL')
if not (0 < len(manifest['description']) <= 250) or len(manifest['description'].splitlines()) != 1:
    raise ValueError('Invalid Thunderstore description')
if manifest['dependencies'] != ['denikson-BepInExPack_Valheim-5.4.2360']:
    raise ValueError('Unexpected dependency list')
version = manifest['version_number']
if len(version.split('.')) != 3 or not all(n.isdecimal() for n in version.split('.')):
    raise ValueError('Expected major.minor.patch')
for name in ('README.md', 'CHANGELOG.md'):
    if version not in files[name].read_text(encoding='utf-8'):
        raise ValueError('Version missing in ' + name)
icon = files['icon.png'].read_bytes()
if icon[:8] != b'\x89PNG\r\n\x1a\n' or unpack('>II', icon[16:24]) != (256, 256):
    raise ValueError('Expected a 256 x 256 PNG')
archive = BytesIO()
with ZipFile(archive, 'w') as z:
    for entry, path in files.items():
        z.writestr(ZipInfo(entry), path.read_bytes(), compress_type=ZIP_DEFLATED)
with ZipFile(archive) as z:
    if z.namelist() != list(files) or z.testzip() is not None:
        raise ValueError('Archive integrity check failed')
    for entry, path in files.items():
        if z.read(entry) != path.read_bytes():
            raise ValueError('Contents changed for ' + entry)
dist = root / 'dist'
dist.mkdir(exist_ok=True)
package = dist / f"{manifest['name']}-{manifest['version_number']}.zip"
package.write_bytes(archive.getvalue())
if package.read_bytes() != archive.getvalue():
    raise IOError('Failed package readback')
print(package.name, 'SHA-256', sha256(package.read_bytes()).hexdigest().upper())
