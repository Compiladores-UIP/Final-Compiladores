const encoder=new TextEncoder();
const table=Uint32Array.from({length:256},(_,n)=>{
  for(let i=0;i<8;i++) n=(n&1)?0xedb88320^(n>>>1):n>>>1;
  return n;
});
export function zipFiles(files) {
  const local=[],central=[];let offset=0, size=0;
  for(const [path,text] of Object.entries(files)){
    const name=encoder.encode(path),data=encoder.encode(text);
    let crc=0xffffffff;
    for(const byte of data) crc=table[(crc^byte)&255]^(crc>>>8);
    crc=(crc^0xffffffff)>>>0;
    const entry=new Uint8Array(30+name.length+data.length),l=new DataView(entry.buffer);
    l.setUint32(0,0x04034b50,true);l.setUint16(4,20,true);l.setUint16(6,0x800,true);
    l.setUint16(12,33,true);l.setUint32(14,crc,true);l.setUint32(18,data.length,true);l.setUint32(22,data.length,true);l.setUint16(26,name.length,true);
    entry.set(name,30);entry.set(data,30+name.length);
    const c=new Uint8Array(46+name.length),v=new DataView(c.buffer);
    v.setUint32(0,0x02014b50,true);v.setUint16(4,20,true);v.setUint16(6,20,true);v.setUint16(8,0x800,true);
    v.setUint16(14,33,true);v.setUint32(16,crc,true);v.setUint32(20,data.length,true);v.setUint32(24,data.length,true);v.setUint16(28,name.length,true);v.setUint32(42,offset,true);
    c.set(name,46);local.push(entry);central.push(c);offset+=entry.length;size+=c.length;
  }
  const output=new Uint8Array(offset+size+22);
  let cursor=0;for(const block of [...local,...central]) {output.set(block,cursor);cursor+=block.length;}
  const end=new DataView(output.buffer,cursor);end.setUint32(0,0x06054b50,true);end.setUint16(8,local.length,true);end.setUint16(10,local.length,true);end.setUint32(12,size,true);end.setUint32(16,offset,true);
  return output;
}
