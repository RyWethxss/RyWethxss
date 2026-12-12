// Node.js 24. Komutlar için GELISTIRICI.md dosyasına bak.
import { DatabaseSync } from 'node:sqlite';
import { existsSync, readFileSync, writeFileSync, mkdirSync, renameSync } from 'node:fs';
import { resolve, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const [command, dbArg, fileArg]=process.argv.slice(2);
const dbPath=resolve(dbArg||'sozler.db');
if(!['init','import','export'].includes(command))throw Error('init, import veya export seç');
if(command==='init' && existsSync(dbPath))throw Error('Dosya zaten var. Başka bir dosya adı seç.');
if(command!=='init' && !existsSync(dbPath))throw Error('Veritabanı bulunamadı.');
const db=new DatabaseSync(dbPath,{readOnly:command==='export'});
try {
    if(command==='init'){
        db.exec('CREATE TABLE tracks(artist TEXT NOT NULL, title TEXT NOT NULL, album TEXT NOT NULL DEFAULT \'\', payload TEXT NOT NULL, PRIMARY KEY(artist,title,album))');
    }
    if(command!=='export'){
        const source=command==='init'?fileURLToPath(new URL('arsiv.json',import.meta.url)):resolve(fileArg);
        const bundle=JSON.parse(readFileSync(source,'utf8').replace(/^\uFEFF/,''));
        const tracks=Array.isArray(bundle)?bundle:bundle.tracks||[bundle];
        const insert=db.prepare('INSERT INTO tracks(artist,title,album,payload) VALUES(?,?,?,?)');
        db.exec('BEGIN');
        try {
            for(const t of tracks){
                if(!t.title||!(t.lrc||Array.isArray(t.lines)))throw Error('Kayıt eksik');
                insert.run(t.artist||'',t.title,t.album||'',JSON.stringify({lrc:t.lrc,lines:t.lines}));
            }
            db.exec('COMMIT');
        } catch(e){db.exec('ROLLBACK');throw e;}
        console.log(tracks.length,'kayıt eklendi.');
    }else{
        const target=resolve(fileArg||'arsiv-cikti.json');
        if(!target.toLowerCase().endsWith('.json')||target===dbPath)throw Error('Bir JSON çıkış dosyası seç.');
        if(existsSync(target))throw Error('Çıktı zaten var. Yeni bir dosya adı seç.');
        const tracks=db.prepare('SELECT * FROM tracks ORDER BY artist,title').all()
            .map(({artist,title,album,payload})=>({artist,title,album,...JSON.parse(payload)}));
        mkdirSync(dirname(target),{recursive:true});
        const tmp=target+'.'+process.pid+'.tmp';
        writeFileSync(tmp,JSON.stringify({tracks},null,2));
        renameSync(tmp,target);
        console.log(tracks.length,'kayıt aktarıldı.');
    }
} finally {db.close();}
