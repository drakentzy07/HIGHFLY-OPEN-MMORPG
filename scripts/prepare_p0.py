#!/usr/bin/env python3
"""Reconstruct a Unity project from the pinned official package, preserving GUIDs."""
import hashlib, io, json, pathlib, re, sys, tarfile
P=pathlib.Path("unity-p0")
archive=pathlib.Path("OpenMMORPG.unitypackage")
expected="4318dd52253580dc58946743829e2f038b2792f09d34de342e660539c2ab539f"
source_mode = "--source" in sys.argv
if not source_mode:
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
kit=P/"Assets/OpenMMORPG"
if source_mode:
    import shutil, subprocess
    upstream=pathlib.Path("upstream")
    commit=subprocess.check_output(["git","-C",str(upstream),"rev-parse","HEAD"],text=True).strip()
    assert commit=="918e153d56ee6604593afaca70b32bc4f5cf73a7", "Unexpected upstream revision"
    shutil.copytree(upstream,kit,ignore=shutil.ignore_patterns(".git",".github"),dirs_exist_ok=True)
    paths=[str(p) for p in kit.rglob("*") if p.is_file()]
    assert len(paths)>9000, "Incomplete upstream checkout"
    for n in ("00Init-Singleplayer","01Home-Singleplayer","DemoMap","DemoDungeon"):
        assert (kit/"Demo/Scenes"/(n+".unity")).is_file(), "Missing original scene "+n
    assert (kit/"LICENSE").is_file()
    manifest=P/"Packages/manifest.json"
    manifest.parent.mkdir(parents=True,exist_ok=True)
    manifest.write_text(json.dumps({"dependencies":{"com.unity.addressables":"2.9.1","com.unity.ai.navigation":"2.0.14","com.unity.burst":"1.8.30","com.unity.collections":"2.6.8","com.unity.editorcoroutines":"1.1.0","com.unity.inputsystem":"1.20.0","com.unity.mathematics":"1.3.3","com.unity.modules.subsystems":"1.0.0","com.unity.nuget.mono-cecil":"1.11.6","com.unity.nuget.newtonsoft-json":"3.2.2","com.unity.render-pipelines.core":"17.0.4","com.unity.render-pipelines.universal":"17.0.4","com.unity.render-pipelines.universal-config":"17.0.3","com.unity.scriptablebuildpipeline":"2.6.1","com.unity.shadergraph":"17.0.4","com.unity.test-framework":"1.6.0","com.unity.ugui":"2.0.0","com.unity.modules.ai":"1.0.0","com.unity.modules.androidjni":"1.0.0","com.unity.modules.animation":"1.0.0","com.unity.modules.assetbundle":"1.0.0","com.unity.modules.audio":"1.0.0","com.unity.modules.cloth":"1.0.0","com.unity.modules.director":"1.0.0","com.unity.modules.imageconversion":"1.0.0","com.unity.modules.imgui":"1.0.0","com.unity.modules.jsonserialize":"1.0.0","com.unity.modules.particlesystem":"1.0.0","com.unity.modules.physics":"1.0.0","com.unity.modules.physics2d":"1.0.0","com.unity.modules.screencapture":"1.0.0","com.unity.modules.terrain":"1.0.0","com.unity.modules.terrainphysics":"1.0.0","com.unity.modules.tilemap":"1.0.0","com.unity.modules.ui":"1.0.0","com.unity.modules.uielements":"1.0.0","com.unity.modules.unityanalytics":"1.0.0","com.unity.modules.unitywebrequest":"1.0.0","com.unity.modules.unitywebrequestassetbundle":"1.0.0","com.unity.modules.unitywebrequestaudio":"1.0.0","com.unity.modules.unitywebrequesttexture":"1.0.0","com.unity.modules.unitywebrequestwww":"1.0.0","com.unity.modules.vehicles":"1.0.0","com.unity.modules.video":"1.0.0","com.unity.modules.vr":"1.0.0","com.unity.modules.wind":"1.0.0","com.unity.modules.xr":"1.0.0"}},indent=2))
    print("Pinned source commit:",commit)
else:
    with archive.open("rb") as f: paths=unpack(f,{"Assets","ProjectSettings","Packages"})
    assert len(paths)>4000, "Incomplete extraction"
settings=kit/"Tools/Install/OpenMMORPG_Settings.unitypackage"
with settings.open("rb") as f: nested=unpack(f,{"ProjectSettings","Packages","Assets"})
print("Settings package paths:",json.dumps(nested))
if source_mode and not (kit/"Demo/Settings/DemoURP.asset").is_file():
    with (kit/"Tools/Install/Pipelines/OpenMMORPG_URP.unitypackage").open("rb") as f:
        print("URP package paths:",len(unpack(f,{"Assets","ProjectSettings","Packages"})))
assert (kit/"Demo/Settings/DemoURP.asset").is_file(), "Missing URP asset"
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
