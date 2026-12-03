import {readFileSync,readdirSync,lstatSync,mkdirSync,writeFileSync,existsSync,mkdtempSync,renameSync,rmSync} from 'node:fs';
import path from 'node:path';
import {deflateRawSync,inflateRawSync} from 'node:zlib';
const TEXT_EXT = new Set(['.cs','.csproj','.props','.js','.jsx','.ts','.tsx','.css','.json','.md','.txt','.html','.svg','.xml','.sql','.yaml']);
export function normalize(name, bytes) {
  if (/^(?:veratag-umbraco-package\/)?(?:App_Plugins\/VeraTag\/)?assets\/(?:flags|fonts|poppins|icons|logos)\//.test(name)) return bytes;
  if (TEXT_EXT.has(path.extname(name).toLowerCase())) {
    return Buffer.from(bytes.toString("utf8").replace(/\r\n?/g, "\n"), "utf8");
  }
  return bytes;
}
function children(folder, prefix = "") {
  if (!existsSync(folder)) throw new Error(`Missing directory: ${folder}`);
  const entries = [];
  for (const name of readdirSync(folder).sort()) {
    if (name === ".DS_Store" || name === "Thumbs.db") continue;
    const full = path.join(folder, name);
    const rel = prefix ? `${prefix}/${name}` : name;
    const stat = lstatSync(full);
    if (stat.isSymbolicLink())
      throw new Error(`Refusing symlink in release: ${full}`);
    if (stat.isDirectory()) entries.push(...children(full, rel));
    else if (stat.isFile())
      entries.push({ path: rel, bytes: readFileSync(full) });
    else throw new Error(`Unsupported file type in release: ${full}`);
  }
  return entries;
}
export function filesIn(folder, prefix) {
  return children(folder).map((item) => ({
    path: `${prefix}/${item.path}`,
    bytes: normalize(`${prefix}/${item.path}`, item.bytes),
  }));
}
export function entry(filePath, name) {
  if (!existsSync(filePath))
    throw new Error(`Missing release input: ${filePath}`);
  const stat = lstatSync(filePath);
  if (!stat.isFile() || stat.isSymbolicLink()) throw new Error(`Not a regular release file: ${filePath}`);
  return { path: name, bytes: normalize(name, readFileSync(filePath)) };
}
export function textEntry(name, data) {
  return { path: name, bytes: normalize(name, Buffer.from(data, "utf8")) };
}
function checkRelative(name) {
  if (
    !name ||
    name.startsWith("/") || /^[A-Za-z]:/.test(name) ||
    name.includes("\\") ||
    name.split("/").some((p) => p === ".." || p === "." || !p)
  ) {
    throw new Error(`Unsafe ZIP path: ${name}`);
  }
}
// Deterministic ZIP; sorted names, 2020-01-01 timestamps, no filesystem metadata.
// CRC32 and ZIP local/central headers are written using the Node standard library only.
const CRC_TABLE = Uint32Array.from({ length: 256 }, (_, k) => {
  let c = k;
  for (let n = 0; n < 8; n++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
  return c >>> 0;
});
export function crc32(bytes) {
  let c = 0xffffffff;
  for (const b of bytes) c = CRC_TABLE[(c ^ b) & 255] ^ (c >>> 8);
  return (c ^ 0xffffffff) >>> 0;
}
export function zipEntries(items, output) {
  const names = new Set();
  const locals = [],
    centrals = [];
  let offset = 0;
  for (const { path: filename, bytes } of [...items].sort((a, b) =>
    a.path < b.path ? -1 : a.path > b.path ? 1 : 0,
  )) {
    checkRelative(filename);
    if (names.has(filename)) throw new Error(`Duplicate ZIP file: ${filename}`);
    names.add(filename);
    const name = Buffer.from(filename, "utf8");
    const data = deflateRawSync(bytes, { level: 9 });
    const crc = crc32(bytes);
    if (
      name.length > 65535 ||
      bytes.length > 0xffffffff ||
      data.length > 0xffffffff ||
      offset > 0xffffffff
    ) {
      throw new Error("ZIP64 is not supported by this small release builder.");
    }
    const local = Buffer.alloc(30);
    local.writeUInt32LE(0x04034b50, 0);
    local.writeUInt16LE(20, 4);
    local.writeUInt16LE(0x0800, 6);
    local.writeUInt16LE(8, 8);
    local.writeUInt16LE(0, 10);
    local.writeUInt16LE(((2020 - 1980) << 9) | (1 << 5) | 1, 12);
    local.writeUInt32LE(crc, 14);
    local.writeUInt32LE(data.length, 18);
    local.writeUInt32LE(bytes.length, 22);
    local.writeUInt16LE(name.length, 26);
    locals.push(local, name, data);
    const central = Buffer.alloc(46);
    central.writeUInt32LE(0x02014b50, 0);
    central.writeUInt16LE((3 << 8) | 20, 4);
    central.writeUInt16LE(20, 6);
    central.writeUInt16LE(0x0800, 8);
    central.writeUInt16LE(8, 10);
    central.writeUInt16LE(0, 12);
    central.writeUInt16LE(((2020 - 1980) << 9) | (1 << 5) | 1, 14);
    central.writeUInt32LE(crc, 16);
    central.writeUInt32LE(data.length, 20);
    central.writeUInt32LE(bytes.length, 24);
    central.writeUInt16LE(name.length, 28);
    central.writeUInt32LE((0o100644 << 16) >>> 0, 38);
    central.writeUInt32LE(offset, 42);
    centrals.push(central, name);
    offset += local.length + name.length + data.length;
  }
  if (names.size > 65535) throw new Error("ZIP entry limit exceeded");
  const centralBytes = centrals.reduce((n, b) => n + b.length, 0);
  const end = Buffer.alloc(22);
  end.writeUInt32LE(0x06054b50, 0);
  end.writeUInt16LE(names.size, 8);
  end.writeUInt16LE(names.size, 10);
  end.writeUInt32LE(centralBytes, 12);
  end.writeUInt32LE(offset, 16);
  mkdirSync(path.dirname(output), { recursive: true });
  const pending = mkdtempSync(path.join(path.dirname(output),'.zip-'));
  try {
    const temporary = path.join(pending,'archive.zip');
    writeFileSync(temporary, Buffer.concat([...locals, ...centrals, end]));
    renameSync(temporary,output);
  } finally { rmSync(pending,{recursive:true,force:true}); }
  return output;
}

export function readZipDirectory(bytes) {
  const end = bytes.length - 22;
  if (end < 0 || bytes.readUInt32LE(end) !== 0x06054b50 || bytes.readUInt16LE(end + 20) !== 0) throw new Error('Unsupported or invalid ZIP end record');
  const count = bytes.readUInt16LE(end + 10);
  let offset = bytes.readUInt32LE(end + 16);
  const entries = new Map();
  for (let i = 0; i < count; i++) {
    if (offset + 46 > end || bytes.readUInt32LE(offset) !== 0x02014b50) throw new Error('Invalid ZIP central entry');
    const length = bytes.readUInt16LE(offset + 28);
    const extra = bytes.readUInt16LE(offset + 30);
    const comment = bytes.readUInt16LE(offset + 32);
    if (offset + 46 + length + extra + comment > end) throw new Error('Truncated ZIP central entry');
    const name = bytes.toString('utf8', offset + 46, offset + 46 + length);
    checkRelative(name);
    if (entries.has(name)) throw new Error(`Duplicate ZIP entry ${name}`);
    entries.set(name, {crc:bytes.readUInt32LE(offset + 16), size:bytes.readUInt32LE(offset + 24), compressed:bytes.readUInt32LE(offset + 20), method:bytes.readUInt16LE(offset + 10), offset:bytes.readUInt32LE(offset + 42)});
    offset += 46 + length + extra + comment;
  }
  if (offset !== end) throw new Error('Unexpected ZIP central-directory size');
  return entries;
}
export function readZipEntry(bytes, entry) {
  const offset = entry.offset;
  if (offset + 30 > bytes.length || bytes.readUInt32LE(offset) !== 0x04034b50) throw new Error('Invalid ZIP local entry');
  const start = offset + 30 + bytes.readUInt16LE(offset + 26) + bytes.readUInt16LE(offset + 28);
  const compressed = bytes.subarray(start, start + entry.compressed);
  if (compressed.length !== entry.compressed) throw new Error('Truncated ZIP local entry');
  const result = entry.method === 0 ? compressed : entry.method === 8 ? inflateRawSync(compressed) : null;
  if (result === null || result.length !== entry.size || crc32(result) !== entry.crc) throw new Error('ZIP entry integrity mismatch');
  return result;
}
export function verifyNuget(bytes, version) {
  const entries = readZipDirectory(bytes);
  const nuspec = entries.get('Kladero.VeraTag.Umbraco.nuspec');
  if (!nuspec) throw new Error('NuGet manifest missing');
  const xml = readZipEntry(bytes, nuspec).toString('utf8');
  if (!xml.includes('<id>Kladero.VeraTag.Umbraco</id>') || !xml.includes(`<version>${version}</version>`) || !/id="Umbraco\.Cms\.Web\.Common"\s+version="\[17\.7\.1\]"/.test(xml)) throw new Error('NuGet metadata mismatch');
  for (const name of ['lib/net10.0/Kladero.VeraTag.Umbraco.dll', 'staticwebassets/App_Plugins/VeraTag/umbraco-package.json', 'staticwebassets/App_Plugins/VeraTag/assets/admin/veratag-admin-ui.js', 'staticwebassets/App_Plugins/VeraTag/assets/admin/veratag-admin-ui.css', 'nuget-icon.png', 'README.md', 'LICENSE', 'TRADEMARKS.md', 'THIRD_PARTY_NOTICES.txt']) {
    if (!entries.has(name)) throw new Error(`Missing NuGet resource ${name}`);
  }
  return entries;
}

// All backoffice resources in the immutable package must agree with the public runtime tree.
export function verifyNugetRuntime(bytes, version, runtimeEntries) {
  const entries = verifyNuget(bytes, version);
  const prefix = 'staticwebassets/';
  const expected = new Set();
  for (const item of runtimeEntries) {
    const name = prefix + item.path;
    expected.add(name);
    const packed = entries.get(name);
    if (!packed || !normalize(item.path,readZipEntry(bytes,packed)).equals(item.bytes)) throw new Error(`NuGet runtime resource differs: ${item.path}`);
  }
  for (const name of entries.keys()) if ((name.startsWith(prefix+'App_Plugins/') || /^content(?:Files)?\//.test(name)) && !expected.has(name)) throw new Error(`Unexpected NuGet runtime resource: ${name}`);
}
