import { publish, home } from './player.mjs';
import { existsSync, statSync } from 'node:fs';
import { join } from 'node:path';

const file=join(home,'now-playing.json');
if (existsSync(file) && Date.now()-statSync(file).mtimeMs<6000) {
    throw Error('Başka bir bağlantı etkin. Durdurduktan sonra 6 saniye bekle.');
}
const start=performance.now();
const data={artist:'Süzül',title:'Gece Yolculuğu',album:'Örnek',duration:12};
console.log('12 saniyelik sessiz oynatıcı örneği başladı.');
function step(){
    const t=(performance.now()-start)/1000;
    publish({...data, position:Math.min(t,12), playing:t<12,
        level:0.52+0.42*Math.sin(7*t)});
    if(t<12)setTimeout(step,200);
    else console.log('Örnek tamamlandı.');
}
step();
