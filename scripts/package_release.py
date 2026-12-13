"""Package a built connector, without publishing or including local settings."""
import argparse
import hashlib
import json
import re
import zipfile
from datetime import datetime, timezone
from pathlib import Path
from urllib.parse import urlsplit

p = argparse.ArgumentParser(description=__doc__)
p.add_argument('--assembly', type=Path, required=True)
p.add_argument('--output', type=Path, default=Path('dist'))
p.add_argument('--version', default='0.2.1.0')
p.add_argument('--target-abi', default='12.4.0.0')
p.add_argument('--download-url', help='Optional real HTTPS release URL, used to generate a Jellyfin catalog')
a = p.parse_args()
if not re.fullmatch(r'\d+\.\d+\.\d+\.\d+', a.version) or not re.fullmatch(r'\d+\.\d+\.\d+\.\d+', a.target_abi):
    p.error('Use four numeric components for version and target ABI.')
if not a.assembly.is_file() or a.assembly.name != 'YomiNexusConnector.dll':
    p.error('Provide the built YomiNexusConnector.dll file.')
if a.download_url:
    uri = urlsplit(a.download_url)
    if uri.scheme != 'https' or not uri.hostname or uri.username or uri.password or uri.query or uri.fragment:
        p.error('The download URL must be a public HTTPS release URL without credentials or query parameters.')
a.output.mkdir(parents=True, exist_ok=True)
target = a.output / f'yominexus-connector-{a.version}.zip'
info = zipfile.ZipInfo('YomiNexusConnector.dll', (1980, 1, 1, 0, 0, 0))
info.compress_type = zipfile.ZIP_DEFLATED
with zipfile.ZipFile(target, 'w') as archive:
    archive.writestr(info, a.assembly.read_bytes())
data = target.read_bytes()
(target.with_suffix('.zip.sha256')).write_text(hashlib.sha256(data).hexdigest() + '  ' + target.name + '\n')
if a.download_url:
    catalog = [{'name': 'YomiNexus Connector', 'guid': '948e05fb-afca-42dc-82a0-6404a0dce0be',
                'overview': 'Manga and webtoon requests and reading in Jellyfin Web',
                'description': 'Connect Jellyfin Web to your YomiNexus server. Requires File Transformation.',
                'owner': 'Gakuto-sama', 'category': 'General', 'versions': [{
                    'version': a.version, 'targetAbi': a.target_abi, 'sourceUrl': a.download_url,
                    'checksum': hashlib.md5(data, usedforsecurity=False).hexdigest(),
                    'timestamp': datetime.now(timezone.utc).isoformat(),
                    'changelog': 'First YomiNexus catalog release. Migrates previous plugin settings. Update the server to YomiNexus before enabling.'}]}]
    (a.output / 'manifest.json').write_text(json.dumps(catalog, indent=2, ensure_ascii=False) + '\n', encoding='utf-8')
print(target)
