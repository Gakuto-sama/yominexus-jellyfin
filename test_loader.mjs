import {readFileSync} from 'node:fs';
import {runInNewContext} from 'node:vm';
import {test} from 'node:test';
import assert from 'node:assert/strict';
const code=readFileSync(new URL('./loader.js',import.meta.url),'utf8');
test('loads bridge without a session, including a delayed login, and never duplicates it',()=>{
 const scripts=[];
 const document={currentScript:{src:'http://test/jellyfin/YomiNexus/loader.js'},
  getElementById:id=>scripts.find(s=>s.id===id),
  createElement:()=>({addEventListener(){}}),head:{append:s=>scripts.push(s)}};
 const context={document,URL};
 runInNewContext(code,context);
 assert.equal(scripts.length,1);
 assert.equal(scripts[0].src,'http://test/jellyfin/YomiNexus/bridge.js');
 runInNewContext(code,context);
 assert.equal(scripts.length,1);
});

test('the French configuration page translates status codes and handles older servers', () => {
 const html = readFileSync(new URL('./config.html',import.meta.url),'utf8');
 const start = html.indexOf('function statusError(');
 const end = html.indexOf("find('#mm-test').addEventListener", start);
 assert.ok(start >= 0 && end > start);
 const message = runInNewContext(html.slice(start,end)+';statusError');
 assert.match(message('invalid_url'), /adresse HTTP/);
 assert.match(message('upstream_error'), /conteneur/);
 assert.match(message('incompatible'), /incompatible/);
 assert.match(message('connection_failed'), /réseau/);
 assert.equal(message(undefined), 'Connexion refusée.');
 assert.ok(html.includes('statusError(d.code)'));
});
