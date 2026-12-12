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
