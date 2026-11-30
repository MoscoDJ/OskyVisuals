// Pone icono e informacion de version al .exe de Windows sin necesitar Wine (resedit = JS puro)
const fs = require('fs');
const ResEdit = require('resedit');
const exePath = process.argv[2];
const icoPath = process.argv[3];
const ver = process.argv[4] || '1.0.0';
const exe = ResEdit.NtExecutable.from(fs.readFileSync(exePath), { ignoreCert: true });
const res = ResEdit.NtExecutableResource.from(exe);
const ico = ResEdit.Data.IconFile.from(fs.readFileSync(icoPath));
const groups = ResEdit.Resource.IconGroupEntry.fromEntries(res.entries);
const gid = groups.length ? groups[0].id : 1;
const lang = groups.length ? groups[0].lang : 1033;
ResEdit.Resource.IconGroupEntry.replaceIconsForResource(res.entries, gid, lang, ico.icons.map(i => i.data));
const vi = ResEdit.Resource.VersionInfo.fromEntries(res.entries)[0] || ResEdit.Resource.VersionInfo.createEmpty();
const [a, b, c] = ver.split('.').map(Number);
vi.setFileVersion(a, b, c, 0, 1033); vi.setProductVersion(a, b, c, 0, 1033);
vi.setStringValues({ lang: 1033, codepage: 1200 }, {
  ProductName: 'OskyVisuals', FileDescription: 'OskyVisuals - visuales audiorritmicos',
  CompanyName: 'Osky', LegalCopyright: 'Osky', OriginalFilename: 'OskyVisuals.exe', InternalName: 'OskyVisuals'
});
vi.outputToResourceEntries(res.entries);
res.outputResource(exe);
fs.writeFileSync(exePath, Buffer.from(exe.generate()));
console.log('exe meta ok:', exePath);
