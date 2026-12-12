// Node.js ile bağımsız oynatıcı bağlantısı. Bir ses dosyası çalmaz.
// Kendi uygulamandan publish() çağırabilir veya demo.mjs çalıştırabilirsin.
import { mkdirSync, renameSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

export const home = process.env.SUZUL_HOME || join(process.env.LOCALAPPDATA, 'Suzul');

export function publish({ artist='', title, album='', position, duration=0,
                          playing=true, rate=1, level=-1 }) {
    if (typeof title !== 'string' || !title.trim()) throw Error('Şarkı adı gerekli');
    if (![position,duration,rate,level].every(Number.isFinite) ||
        position<0 || duration<0 || rate<=0 || rate>5 || level>1 || level< -1)
        throw Error('Geçersiz zaman, hız veya seviye');
    mkdirSync(home,{recursive:true});
    const dst=join(home,'now-playing.json');
    const tmp=dst+'.'+process.pid+'.tmp';
    writeFileSync(tmp, JSON.stringify({artist,title,album,position,duration,playing,rate,level}),'utf8');
    renameSync(tmp,dst);
}
