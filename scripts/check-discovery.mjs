import fs from 'node:fs';
import assert from 'node:assert/strict';
const m=JSON.parse(fs.readFileSync('raptor.json','utf8'));
assert.equal(m.id,'raptor-toolbox');
assert.equal(m.schemaVersion,'1.0');
assert.equal(m.repository,'raptorzenith/Raptor-ToolBox');
assert.equal(m.type,'desktop');
assert.equal(m.category,'utilities');
assert.match(m.version,/^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(-(alpha|beta|nightly)\.[1-9]\d*)?$/);
assert.equal(m.channel,m.version.split('-')[1]?.split('.')[0]??'stable');
const tag='v'+m.version;
assert.equal(m.distribution.releaseTag,tag);
if(process.env.GITHUB_REF_TYPE==='tag')assert.equal(process.env.GITHUB_REF_NAME,tag);
assert.ok(fs.readFileSync('CHANGELOG.md','utf8').includes('## '+m.version+' '));
for(const lang of ['fr','en'])assert.ok(m.description[lang].trim());
for(const f of [m.sourceEntry,m.links.documentation,m.links.changelog,'LICENSE',m.assets.icon,m.assets.banner,m.assets.cover,...m.assets.screenshots]){
 assert.ok(!f.includes('..') && fs.statSync(f).size>0,f);
}
for(const [f,w,h] of [[m.assets.icon,512,512],[m.assets.banner,1920,600],[m.assets.cover,600,800]]){
 const b=fs.readFileSync(f);
 assert.equal(b.readUInt32BE(16),w);assert.equal(b.readUInt32BE(20),h);
}
for(const [i,pair] of ['Portable exe','Portable zip','Setup exe'].entries()){
 const [kind,format]=pair.split(' ');
 const filename='RaptorToolBox-'+kind+'-x64-'+tag+'.'+format;
 assert.deepEqual(m.distribution.packages[i],{platform:'windows-x64',filename,format,executable:i?'Raptor-ToolBox.exe':filename});
}
assert.equal(m.distribution.packages.length,3);
assert.equal(m.capabilities.requiresAdmin,false);
console.log(m.id,tag,'OK');
