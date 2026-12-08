#!/usr/bin/env python3
"""Reconstruct a Unity project from the pinned official package, preserving GUIDs."""
import hashlib, io, json, pathlib, re, sys, tarfile
P=pathlib.Path("unity-p0")
archive=pathlib.Path("OpenMMORPG.unitypackage")
expected="4318dd52253580dc58946743829e2f038b2792f09d34de342e660539c2ab539f"
assert hashlib.file_digest(archive.open("rb"),"sha256").hexdigest()==expected,"Upstream package checksum mismatch"
P.mkdir(exist_ok=True)
def unpack(source, allowed):
    import tempfile, gzip, shutil
    with tempfile.TemporaryFile() as raw:
        with gzip.GzipFile(fileobj=source) as gz: shutil.copyfileobj(gz,raw,1024*1024)
        raw.seek(0)
        return unpack_raw(raw, allowed)
def unpack_raw(source, allowed):
    with tarfile.open(fileobj=source,mode="r:") as t:
        # Unity exports UPM dependencies as a special non-GUID entry.
        for m in t.getmembers():
            if m.isfile() and m.name.lstrip("./") in ("packagemanagermanifest/asset","packagemanagermanifest") and m.size<1048576:
                doc=json.load(t.extractfile(m))
                if isinstance(doc,dict) and isinstance(doc.get("dependencies"),dict):
                    dst=P/"Packages/manifest.json"
                    if not dst.exists():
                        dst.parent.mkdir(parents=True,exist_ok=True)
                        dst.write_text(json.dumps(doc,indent=2))
                    print("Official package dependencies:",json.dumps(doc))
        groups={}
        for m in t.getmembers():
            if not m.isfile(): continue
            parts=m.name.lstrip("./").split("/")
            if len(parts)==2 and re.fullmatch(r"[0-9a-fA-F]{32}",parts[0]):
                groups.setdefault(parts[0],{})[parts[1]]=m
        out=[]
        for g in groups.values():
            if "pathname" not in g: continue
            name=t.extractfile(g["pathname"]).read().decode("utf-8").strip()
            path=pathlib.PurePosixPath(name)
            if path.is_absolute() or ".." in path.parts or not path.parts or path.parts[0] not in allowed: continue
            dest=P.joinpath(*path.parts)
            dest.parent.mkdir(parents=True,exist_ok=True)
            if "asset" in g:
                with dest.open("wb") as f:
                    import shutil
                    shutil.copyfileobj(t.extractfile(g["asset"]),f)
            else: dest.mkdir(exist_ok=True)
            if "asset.meta" in g and path.parts[0]=="Assets":
                dest.with_name(dest.name+".meta").write_bytes(t.extractfile(g["asset.meta"]).read())
            out.append(name)
        return out
with archive.open("rb") as f: paths=unpack(f,{"Assets","ProjectSettings","Packages"})
assert len(paths)>4000, "Incomplete extraction"
kit=P/"Assets/OpenMMORPG"
settings=kit/"Tools/Install/OpenMMORPG_Settings.unitypackage"
with settings.open("rb") as f: nested=unpack(f,{"ProjectSettings","Packages","Assets"})
print("Settings package paths:",json.dumps(nested))
# Some releases store their project settings under Assets for the installer's copy step.
for name in ("DynamicsManager.asset","InputManager.asset","ProjectSettings.asset","QualitySettings.asset","TagManager.asset","TimeManager.asset"):
    dest=P/"ProjectSettings"/name
    if not dest.exists():
        candidates=[P/n for n in nested if pathlib.PurePosixPath(n).name==name and (P/n).is_file()]
        if len(candidates)!=1: raise RuntimeError("Cannot locate official project setting: "+name)
        dest.parent.mkdir(parents=True,exist_ok=True)
        dest.write_bytes(candidates[0].read_bytes())
for path in kit.rglob("*.cs"):
    if any(x in path.name.lower() for x in ("package","dependenc","install")):
        try: data=path.read_text(errors="replace")
        except OSError: continue
        lines=[s.strip() for s in data.splitlines() if "com.unity." in s or "https://github.com/" in s]
        if lines: print("PACKAGE HINTS",path.relative_to(P),json.dumps(lines[:100]))
for path in sorted(kit.rglob("DemoURP*.asset")): print("PIPELINE",path.relative_to(P))
for name in ("CREDITS.md","Third-Party Notices.txt"):
    for path in kit.rglob(name): print("LICENSE NOTICE",path.relative_to(P))
print("Extracted",len(paths),"paths")
