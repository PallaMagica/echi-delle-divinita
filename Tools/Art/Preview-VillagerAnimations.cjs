// Package the exported PNG frames as transparent animated PNG review files.
// No image generation or redrawing: previews enlarge the existing pixels 12x.
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const root = path.resolve(__dirname, '../..');
const campfire = process.argv.includes('--campfire');
const input = path.join(root, campfire ? 'Game/Assets/Art/Resources/Buildings' : 'Game/Assets/Art/Characters/Resources/VillagerPng');
const output = path.join(root, campfire ? 'ArtSources/Founding' : 'ArtSources/Characters/Animations');
const signature = Buffer.from([137,80,78,71,13,10,26,10]);
function crc32(data) {
  let crc = 0xffffffff;
  for (const byte of data) {
    crc ^= byte;
    for (let b=0;b<8;b++) crc = (crc>>>1) ^ ((crc&1) ? 0xedb88320 : 0);
  }
  return (crc ^ 0xffffffff) >>> 0;
}
function chunk(type, data) {
  const name=Buffer.from(type), size=Buffer.alloc(4), crc=Buffer.alloc(4);
  size.writeUInt32BE(data.length); crc.writeUInt32BE(crc32(Buffer.concat([name,data])));
  return Buffer.concat([size,name,data,crc]);
}
function decode(file) {
  const png=fs.readFileSync(file), pieces=[];
  let w,h;
  for(let offset=8;offset<png.length;) {
    const len=png.readUInt32BE(offset), type=png.toString('ascii',offset+4,offset+8);
    const data=png.subarray(offset+8,offset+8+len);
    if(type==='IHDR') {
      w=data.readUInt32BE(0); h=data.readUInt32BE(4);
      if(w!==16 || h!==16 || data[8]!==8 || data[9]!==6 || data[12]!==0)
        throw new Error('Expected noninterlaced 16px RGBA PNG: '+file);
    }
    if(type==='IDAT') pieces.push(data);
    offset+=len+12;
  }
  const packed=zlib.inflateSync(Buffer.concat(pieces)), raw=Buffer.alloc(w*h*4), stride=w*4;
  for(let y=0;y<h;y++) {
    const filter=packed[y*(stride+1)];
    for(let x=0;x<stride;x++) {
      const a=x>=4?raw[y*stride+x-4]:0, b=y?raw[(y-1)*stride+x]:0;
      const c=y&&x>=4?raw[(y-1)*stride+x-4]:0;
      let predict=0;
      if(filter===1) predict=a;
      if(filter===2) predict=b;
      if(filter===3) predict=Math.floor((a+b)/2);
      if(filter===4) {
        const p=a+b-c, pa=Math.abs(p-a), pb=Math.abs(p-b), pc=Math.abs(p-c);
        predict=pa<=pb&&pa<=pc?a:pb<=pc?b:c;
      }
      if(filter>4) throw new Error('Unsupported PNG filter');
      raw[y*stride+x]=(packed[y*(stride+1)+1+x]+predict)&255;
    }
  }
  return raw;
}
function animate(name, clip, frames, delay) {
  const size=192, ihdr=Buffer.alloc(13), actl=Buffer.alloc(8);
  ihdr.writeUInt32BE(size,0); ihdr.writeUInt32BE(size,4); ihdr[8]=8; ihdr[9]=6;
  actl.writeUInt32BE(frames.length,0);
  const chunks=[signature,chunk('IHDR',ihdr),chunk('acTL',actl)];
  let sequence=0;
  for(const [index,frame] of frames.entries()) {
    const file = campfire && frame === 0
      ? path.join(root, 'Game/Assets/Art/Terrain/IslandBiomeSprites/sprites/buildings/campfire.png')
      : path.join(input,`${clip}_${frame}.png`);
    const pixels=decode(file);
    const scan=Buffer.alloc((size*4+1)*size);
    for(let y=0;y<size;y++) for(let x=0;x<size;x++) {
      const src=(Math.floor(y/12)*16+Math.floor(x/12))*4;
      pixels.copy(scan,y*(size*4+1)+1+x*4,src,src+4);
    }
    const control=Buffer.alloc(26);
    control.writeUInt32BE(sequence++,0); control.writeUInt32BE(size,4); control.writeUInt32BE(size,8);
    control.writeUInt16BE(Array.isArray(delay) ? delay[index] : delay,20); control.writeUInt16BE(100,22);
    chunks.push(chunk('fcTL',control));
    const compressed=zlib.deflateSync(scan);
    if(index===0) chunks.push(chunk('IDAT',compressed));
    else {
      const seq=Buffer.alloc(4); seq.writeUInt32BE(sequence++);
      chunks.push(chunk('fdAT',Buffer.concat([seq,compressed])));
    }
  }
  chunks.push(chunk('IEND',Buffer.alloc(0)));
  fs.writeFileSync(path.join(output,`${name}-animated.png`),Buffer.concat(chunks));
}
if (campfire) {
  animate('campfire-idle','campfire_idle',[0,1,2,3],20);
  console.log('Exported campfire idle animated PNG.');
} else {
animate('walk','walk',[0,1,2,3],12);
animate('idle','idle',[0,1,2,3,4,5],[45,35,30,35,25,70]);
animate('wood','wood',[0,1,2,3],20);
animate('pebbles','stone',[0,1],20);
animate('mining','stone',[2,3],20);
animate('food','food',[0,1,2,3],20);
console.log('Exported six animated PNG previews with transparent backgrounds.');
}
