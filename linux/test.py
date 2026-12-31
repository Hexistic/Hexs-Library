#!/usr/bin/env python3
"""Tries out the AppImage the way a person would. Usage: test.py <AppImage> <folder for pictures> <part>
Parts: basics, window, center, retroarch, update. Each one uses a home folder of its own."""
import base64, hashlib, json, os, re, shutil, signal, struct, subprocess, sys, tempfile, time, urllib.error, urllib.request

APP, SHOTS, PART = os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2]), sys.argv[3]
os.makedirs(SHOTS, exist_ok=True)
HOME = tempfile.mkdtemp(prefix="hexhome-")
DATA = HOME + "/.local/share/hexs-library"
ENV = {k: v for k, v in os.environ.items() if not k.startswith("XDG_") or k in ("XDG_CURRENT_DESKTOP", "XDG_RUNTIME_DIR", "XDG_SESSION_TYPE")}
ENV["HOME"] = HOME
fails, passed, running = [], 0, []


def check(what, ok, more=""):
    global passed
    print(("  ok   " if ok else "  FAIL ") + what + ("" if ok else "  <<< " + str(more)[:600]), flush=True)
    if ok: passed += 1
    else: fails.append(what); print("::error title=%s::%s" % (PART, (what + " <<< " + str(more)[:500]).replace("\n", " / ")), flush=True)
    return ok


def start(*args, **env):
    p = subprocess.Popen([APP, *args], env={**ENV, **env}, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, start_new_session=True)
    running.append(p)
    return p


def base():
    return "http://localhost:" + open(DATA + "/port.txt").read().strip()


def page(path, raw=False):
    with urllib.request.urlopen(base() + path, timeout=60) as r: return r.read() if raw else r.read().decode()


def wait(f, sec, step=0.4):
    end = time.time() + sec
    while True:
        try:
            v = f()
            if v: return v
        except (OSError, urllib.error.URLError, ValueError): v = None
        if time.time() > end: return v
        time.sleep(step)


def up(sec=60):
    global token
    if not wait(lambda: os.path.exists(DATA + "/port.txt") and page("/"), sec): return False
    token = re.search(r'data-token="(\w+)"', page("/")).group(1)
    return True


def call(name, **a):
    q = urllib.request.Request(base() + "/api/" + name, json.dumps(a).encode(), {"X-Hex": token})
    try:
        with urllib.request.urlopen(q, timeout=150) as r: return json.loads(r.read().decode())
    except urllib.error.HTTPError as e: return {"error": "HTTP %d %s" % (e.code, e.read().decode()[:400])}


def quiet(sec=90): return wait(lambda: not call("state")["busy"], sec)


def write(path, data, mode=None):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f: f.write(data if isinstance(data, bytes) else data.encode())
    if mode: os.chmod(path, mode)
    return path


def stop(p):
    try: os.killpg(p.pid, signal.SIGTERM)
    except ProcessLookupError: pass
    try: p.wait(10)
    except subprocess.TimeoutExpired: os.killpg(p.pid, signal.SIGKILL); p.wait()


def nes(n): return b"NES\x1a\x01\x01\x00\x00" + bytes(8) + bytes([n]) * (16384 + 8192)


def ds():
    b = bytearray(0x1000)
    struct.pack_into("<I", b, 0x68, 0x400)
    for i in range(16): struct.pack_into("<H", b, 0x400 + 0x220 + i * 2, 31 if i == 1 else 31 << 10)
    for i in range(0x200): b[0x400 + 0x20 + i] = 0x11
    t = "Test Game\nMaker".encode("utf-16le"); b[0x400 + 0x340:0x400 + 0x340 + len(t)] = t
    return bytes(b)


def shelf():
    r = HOME + "/My Games é"
    write(r + "/NES/Alpha Quest (USA).nes", nes(1)); write(r + "/NES/It's 100% $HOME & Fun.nes", nes(2)); write(r + "/NES/日本 Game.nes", nes(3))
    write(r + "/gb/Tetris (World) (Rev 1).gb", bytes(0x104) + bytes(32000)); write(r + "/ds/rom.nds", ds()); write(r + "/gb/save.sav", b"x"); write(r + "/readme.txt", "no")
    return r


FAKE = '#!/bin/sh\nenv > "$HOME/env.txt"\nfor a in "$@"; do printf "%s\\n" "$a"; done > "$HOME/said-$(basename "$0").txt"\nexec sleep "${FAKE_SECONDS:-8}"\n'


def shot(name):
    f = SHOTS + "/" + name + ".jpg"
    if KDE:
        if os.environ.get("KWIN_HOW") != "gl": return
        subprocess.run(["spectacle", "-b", "-n", "-f", "-o", "/tmp/shot.png"], timeout=30, capture_output=True, check=False)
        if os.path.exists("/tmp/shot.png"): subprocess.run(["magick", "/tmp/shot.png", "-quality", "45", f], check=False); os.remove("/tmp/shot.png")
    else: subprocess.run(["import", "-window", "root", "-quality", "45", f], check=False)
    if os.path.exists(f): print("SHOT %s %s" % (name, base64.b64encode(open(f, "rb").read()).decode()), flush=True)  # so that it can be looked at in the log


KDE = "KDE" in os.environ.get("XDG_CURRENT_DESKTOP", "")


def windows():
    if KDE:  # on Wayland only the window manager knows which windows are open, so it is asked, with a script of its own kind
        at = os.path.getsize(os.environ["KWIN_LOG"]); s = write("/tmp/windows.js", "workspace.windowList().forEach(w => console.log('WIN ' + w.caption + ' [' + w.resourceClass + ']')); console.log('WIN done');")
        gd = ["gdbus", "call", "--session", "--dest", "org.kde.KWin", "--object-path"]
        r = subprocess.run(gd + ["/Scripting", "--method", "org.kde.kwin.Scripting.loadScript", s, "hexwindows"], capture_output=True, text=True, timeout=20); n = re.search(r"\((-?\d+)", r.stdout)
        if not n: return "KWin did not answer: " + r.stdout + r.stderr
        r = subprocess.run(gd + ["/Scripting/Script" + n.group(1), "--method", "org.kde.kwin.Script.run"], capture_output=True, text=True, timeout=20); time.sleep(0.5)
        subprocess.run(gd + ["/Scripting", "--method", "org.kde.kwin.Scripting.unloadScript", "hexwindows"], capture_output=True, timeout=20)
        with open(os.environ["KWIN_LOG"], errors="replace") as f: f.seek(at); return "\n".join(l.split("WIN ", 1)[1].strip() for l in f if "WIN " in l) + r.stderr
    r = subprocess.run("for w in $(xdotool search --onlyvisible --name . 2>/dev/null); do xdotool getwindowname $w; done", shell=True, capture_output=True, text=True)
    return r.stdout


def basics():
    root = shelf()
    write(HOME + "/.local/bin/mesen", FAKE, 0o755); write(HOME + "/bin/not-executable/PPSSPP-1.AppImage", b"\x7fELF" + bytes(60), 0o644)
    write(HOME + "/.local/bin/dolphin", FAKE, 0o755)  # what KDE's file manager is called
    p = start("--no-window")
    if not check("it starts", up(), p.poll()):
        p.kill(); print(p.stdout.read()); return
    check("the page knows this is Linux", 'data-os="linux"' in page("/"))
    for f in ("/app.js", "/center.js", "/characters.tsv", "/nsfw/weights.bin", "/cinema.css"): check("serves " + f, len(page(f, True)) > 1000)
    check("a stranger is turned away", "403" in str(subprocess.run(["curl", "-s", "-o", "/dev/null", "-w", "%{http_code}", "-d", "{}", base() + "/api/state"], capture_output=True, text=True).stdout))
    q = start("--no-window")
    try: check("a second start leaves the first alone", q.wait(40) == 0)
    except subprocess.TimeoutExpired: check("a second start leaves the first alone", False, "it kept running"); stop(q)
    s = call("addfolder", path=root + "/"); check("a folder can be added", s.get("folders") and s["folders"][0]["path"] == root, s)
    quiet(150); s = call("state"); by = {g["path"].split("/")[-1]: g for g in s["games"]}
    check("all five games are found", len(s["games"]) == 5 and "日本 Game.nes" in by and "It's 100% $HOME & Fun.nes" in by, list(by))
    check("nothing else is", not any(x.endswith((".sav", ".txt")) for x in by), list(by))
    d = by.get("rom.nds", {}); check("a DS game's own name and icon are read", d.get("title", "").startswith("Test Game") and d.get("art") == "icon", d)
    icon = page("/cover/" + d["id"], True); check("the icon is a real picture", icon[:4] == b"\x89PNG", icon[:20]); write(SHOTS + "/icon.png", icon)
    t = by.get("Tetris (World) (Rev 1).gb", {})
    c = page("/cover/" + t["id"], True) if t.get("art") == "box" else b""; check("a cover is found and redrawn", len(c) > 3000, t.get("art")); write(SHOTS + "/cover.img", c)
    check("details are looked up", t.get("dev"), t)

    s = call("detect"); quiet(120); s = call("state"); e = {x["id"]: x["path"] for x in s["emus"]}
    check("an emulator is found", e.get("mesen") == HOME + "/.local/bin/mesen", e)
    check("KDE's file manager isn't taken for the Dolphin emulator", "dolphin" not in e, e)
    check("a program that may not run isn't connected by itself", "ppsspp" not in e, e)
    g = by["It's 100% $HOME & Fun.nes"]; r = call("launch", id=g["id"]); check("a game starts", not r.get("error"), r.get("error"))
    said = wait(lambda: open(HOME + "/said-mesen.txt").read(), 10) or ""
    check("the emulator gets the exact file name", said.strip().split("\n")[-1] == g["path"], said)
    env = open(HOME + "/env.txt").read(); check("the AppImage keeps its own settings to itself", "APPIMAGE=" not in env and "APPDIR=" not in env)
    check("it shows as playing", g["id"] in call("state")["playing"])
    check("starting it twice is refused", "already running" in call("launch", id=g["id"]).get("error", ""))
    wait(lambda: not call("state")["playing"], 40); now = [x for x in call("state")["games"] if x["id"] == g["id"]][0]
    check("play time is counted", 5 <= now["seconds"] <= 16 and now["plays"] == 1, now["seconds"])
    r = call("game", id=g["id"], note="hé <b>", rating=8, fav=True, status="done"); check("notes, ratings and favourites are taken", not r.get("error"), r.get("error"))

    kept = json.load(open(DATA + "/library.json", encoding="utf-8-sig")); check("the library is saved", len(kept["games"]) == 5 and kept["folders"] == [root])
    stop(p); time.sleep(1); os.remove(DATA + "/port.txt")
    p = start("--no-window"); check("it starts again", up()); quiet(60); s = call("state")
    again = [x for x in s["games"] if x["id"] == g["id"]][0]; check("everything is still there", len(s["games"]) == 5 and again["plays"] == 1 and again["seconds"] >= 5 and again["note"] == "hé <b>" and again["rating"] == 8 and again["fav"], again)
    shutil.copy(g["path"], root + "/NES/Fresh Game.nes"); check("a new file is noticed by itself", wait(lambda: any(x["path"].endswith("Fresh Game.nes") for x in call("state")["games"]), 40, 1))
    r = call("connect", id="snes9x", path=root + "/readme.txt"); check("a text file isn't accepted as an emulator", "isn't a program" in r.get("error", ""), r.get("error"))
    r = call("setplace", what="games", path="/usr/games"); check("the system's own folders are refused", "belongs to the system" in r.get("error", ""), r)
    r = call("center"); check("the Emulator Center opens", len(r["list"]) == 16); print("   goes in:", r["places"])
    check("the health check runs", not call("healthscan", cats=["files", "emus", "art"]).get("error")); wait(lambda: not call("health")["running"], 60)
    gone = [i["title"] for i in call("health")["list"] if i["kind"] == "missing"]; check("and finds no missing files", not gone, gone)
    r = call("shortcut"); f = HOME + "/.local/share/applications/hexs-library.desktop"; check("it can add itself to the apps menu", os.path.exists(f), r)
    if os.path.exists(f):
        v = subprocess.run(["desktop-file-validate", f], capture_output=True, text=True); check("in the way desktops expect", v.returncode == 0, v.stdout)
        check("pointing at this AppImage", "Exec=\"" + APP + "\"" in open(f).read(), open(f).read()); check("with its icon", os.path.getsize(HOME + "/.local/share/icons/hicolor/256x256/apps/hexs-library.png") > 1000)
    log = DATA + "/errors.log"; check("nothing went wrong unseen", not os.path.exists(log), open(log).read()[:1500] if os.path.exists(log) else "")
    stop(p)


def window():
    root = shelf(); browser = os.environ.get("BROWSER_NAME", "")
    write(HOME + "/bin/none", "x"); more = {}; answers = HOME + "/answers.txt"
    if not KDE:  # writes down what the folder window answered, so that a slip of the typing can be told from a mistake of the app
        real = shutil.which("zenity"); write(HOME + "/listen/zenity", '#!/bin/sh\nout=$("%s" "$@"); code=$?\nprintf "%%s\\n" "$code $out" >> "%s"\nprintf "%%s\\n" "$out"\nexit $code\n' % (real, answers), 0o755)
        more = {"PATH": HOME + "/listen:" + os.environ["PATH"]}
    p = start(**more)
    check("it starts", up())
    ok = wait(lambda: "Hex's Library" in windows(), 60, 1); time.sleep(6); check("a window opens in " + browser, ok, windows()); shot("window-" + browser); print("   windows:", windows().replace("\n", ", "))
    call("addfolder", path=root); quiet(120); time.sleep(4); shot("shelf-" + browser)
    if browser != "firefox":
        import threading
        got = {}
        def ask(name):
            got.clear(); t = threading.Thread(target=lambda: got.update(call(name))); t.start(); return t
        def close(t):
            subprocess.run("pkill -x kdialog; pkill -x zenity", shell=True); t.join(15)
        if KDE:  # once where KWin draws it, to see that it shows; then on the other screen, where keys can be pressed
            t = ask("musicfolder"); seen = wait(lambda: "Choose a folder" in windows(), 30, 1); time.sleep(3); shot("picker-wayland"); check("KDE's folder window opens on Wayland", seen, windows()); close(t)
            write("/tmp/typing", "x")
        os.makedirs(HOME + "/Tunes", exist_ok=True)
        find = lambda: subprocess.run("xdotool search --onlyvisible --name 'Choose a folder' | tail -1", shell=True, capture_output=True, text=True).stdout.strip()
        for go in range(1 if KDE else 3):
            t = ask("musicfolder"); w = wait(find, 30, 1); time.sleep(3); check("the system's folder window opens", w)
            if w:
                subprocess.run(["xdotool", "windowfocus", "--sync", w], timeout=20, check=False)
                if not KDE:  # KDE's starts in the home folder, and Return takes it. Here / opens the line to type in, which takes a moment. The rest is pasted, because the window finishes words by itself while they are typed
                    subprocess.run(["xdotool", "key", "slash"]); time.sleep(1.5); subprocess.run(["xclip", "-selection", "clipboard"], input=(HOME + "/Tunes")[1:], text=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=True); subprocess.run(["xdotool", "key", "ctrl+v"]); time.sleep(1); shot("typed-%d" % go)
                time.sleep(1)
                for _ in range(3):
                    if t.is_alive(): subprocess.run(["xdotool", "key", "Return"]); t.join(4)
            if t.is_alive(): shot("still-open"); close(t)
            if KDE: break
            said = open(answers).read().strip().split("\n")[-1] if os.path.exists(answers) else "nothing"; print("   wanted %s, the window answered: %s" % (HOME + "/Tunes", said), flush=True)
            if said.rstrip("/") == "0 " + HOME + "/Tunes": break
            check("a folder that isn't there is refused", got.get("error") or not said.startswith("0 "), (said, dict(got).get("error")))  # the typing slipped, so once more
        m = call("music").get("folders", []); check("the chosen folder arrives", len(m) == 1 and m[0]["path"].rstrip("/") == HOME + ("" if KDE else "/Tunes"), (m, dict(got).get("error")))
        if KDE: os.remove("/tmp/typing")
        write(HOME + "/Pictures/box.png", base64.b64decode("iVBORw0KGgoAAAANSUhEUgAAAAgAAAAICAIAAABLbSncAAAAEUlEQVR42mP8z4APMOGVHVwAMJ8BD3UFrHkAAAAASUVORK5CYII=")); write(HOME + "/Pictures/notes.txt", "x")
        t = ask("pickpicture")
        seen = wait(lambda: "Choose a picture" in windows(), 30, 1); time.sleep(3); shot("picture-picker"); check("the picture window opens", seen, windows())
        close(t); check("closing it changes nothing", not t.is_alive() and not got.get("error"), got.get("error"))
        g = call("state")["games"][0]; r = call("reveal", id=g["id"]); time.sleep(6); shot("reveal"); check("a file can be shown in the file manager", not r.get("error"), r)
    log = DATA + "/errors.log"; check("nothing went wrong unseen", not os.path.exists(log), open(log).read()[:1500] if os.path.exists(log) else "")
    stop(p)


def job(what, sec):
    j = wait(lambda: next((x for x in call("downloads")["list"] if x["what"] == what and x["state"] in ("done", "failed")), None), sec, 1) or {"state": "timed out"}
    return j


def center():
    p = start("--no-window"); check("it starts", up())
    ids = [e["id"] for e in call("center")["list"]]; none = [e["id"] for e in call("center")["list"] if e["none"]]
    check("three emulators are left to the app store", sorted(none) == ["ares", "scummvm", "stella"], none)
    for i in ids:
        r = call("emuplan", id=i)
        if i in none: check(i + ": says where to get it", "no download that runs on every Linux" in r.get("error", ""), r)
        else: check("%s: %s %s, %s" % (i, r.get("version"), r.get("file"), r.get("size")), not r.get("error") and r["size"] > 1 << 20, r)
    for i in ("snes9x", "melonds", "mesen", "flycast"):
        r = call("emuget", id=i); check(i + ": download begins", not r.get("error"), r.get("error"))
    for i in ("snes9x", "melonds", "mesen", "flycast"):
        j = job(i, 240); f = j.get("where", ""); check(i + ": installed", j["state"] == "done" and os.access(f, os.X_OK), j); print("   ", f, j.get("note"), "checksum" if j.get("proven") else "")
    s = call("state"); check("and connected", {"snes9x", "melonds", "mesen", "flycast"} <= {e["id"] for e in s["emus"] if not e["missing"]}, s["emus"])
    r = call("emuget", id="snes9x"); wait(lambda: not any(x["what"] == "snes9x" and x["state"] in ("active", "waiting", "working") for x in call("downloads")["list"]), 200, 1); j = job("snes9x", 5); check("installing again replaces it", j["state"] == "done", j)
    r = call("emuremove", id="snes9x"); check("and it can be removed", not r.get("error") and not os.path.exists(HOME + "/Hex's Library/Emulators/Snes9x/Snes9x.AppImage"), r)
    r = call("storeget", id="gh-delve"); print("   store:", r.get("error")); l = call("downloads")["list"]; k = [x for x in l if x["kind"] == "game"]
    if k: j = job(k[0]["what"], 90); check("a store game arrives on the shelf", j["state"] == "done" and call("state")["games"], j)
    log = DATA + "/errors.log"; check("nothing went wrong unseen", not os.path.exists(log), open(log).read()[:1500] if os.path.exists(log) else "")
    stop(p)


def retroarch():
    p = start("--no-window"); check("it starts", up())
    r = call("emuget", id="retroarch"); check("RetroArch: download begins", not r.get("error"), r.get("error")); j = job("retroarch", 400); check("RetroArch: unpacked and installed", j["state"] == "done", j); print("   ", j.get("where"))
    r = call("coreget", sys="nes"); check("a core can be fetched", not r.get("error"), r.get("error"))
    j = wait(lambda: next((x for x in call("downloads")["list"] if x["kind"] == "core" and x["state"] in ("done", "failed")), None), 90, 1) or {}; check("and is put where RetroArch looks", j.get("state") == "done" and "/cores/" in j.get("where", ""), j); print("   ", j.get("where"))
    shop = lambda: [g["id"] for g in call("store").get("list", []) if g["sys"] == "nes" and g["kind"] not in ("info", "page")]
    wait(lambda: any(not i.startswith("gh-") for i in shop()), 60, 2); ids = shop(); asked, odd = 0, []
    for i in ids:  # these machines share their connection, so GitHub may have had enough questions; then games from elsewhere do. Any other refusal is a mistake
        why = call("storeget", id=i, agree=True).get("error"); print("    %s: %s" % (i, why or "asked for"), flush=True)
        if not why: asked += 1
        elif not i.startswith("gh-") or "enough questions" not in why: odd.append((i, why))
        if asked == 3 or odd: break
    check("the store hands out its games", asked and not odd, odd or "GitHub refused them all")
    wait(lambda: not any(x["state"] in ("active", "waiting", "working") for x in call("downloads")["list"]), 120, 1); quiet(60)
    games = call("state")["games"]; check("store games arrive", len(games) > 0, (ids[:5], [(x["what"], x["state"], x["error"]) for x in call("downloads")["list"]]))
    if games:
        g = games[0]
        for turn in range(6):
            r = call("launch", id=g["id"]); check("a real game starts in RetroArch: " + g["title"], not r.get("error"), r.get("error")); time.sleep(25); s = call("state")
            need = re.search(r"It needs (\S+), which isn't installed", s.get("launchNote") or "")
            if g["id"] in s["playing"] or not need: break
            print("   the library says:", s["launchNote"])
            if shutil.which("dnf"): how = ["sudo", "dnf", "-yq", "install", re.search(r'install "(.+)"', s["launchNote"]).group(1)]
            else: how = ["sudo", "apt-get", "install", "-yq", {"libjack.so.0": "libjack-jackd2-0"}.get(need.group(1), need.group(1).split(".so")[0])]
            x = subprocess.run(how, capture_output=True, text=True); check("what it asks for can be installed: " + " ".join(how[1:]), x.returncode == 0, x.stdout + x.stderr)
            if x.returncode: break
        shot("retroarch"); check("and keeps running", g["id"] in s["playing"], s.get("launchNote"))
        if g["id"] in s["playing"]: check("an open emulator isn't removed", "is open" in call("emuremove", id="retroarch").get("error", ""))
        subprocess.run("pkill -f _libretro.so", shell=True); wait(lambda: not call("state")["playing"], 20); g = [x for x in call("state")["games"] if x["id"] == g["id"]][0]; check("its play time is counted", g["seconds"] > 15, g["seconds"])
    r = call("emuremove", id="retroarch", saves=False); check("it can be removed, leaving its saves", not r.get("error") and r.get("left"), r)
    stop(p)


def update():
    """Needs three AppImages made for this test beside the first one: old, new and bad. None of them is ever published."""
    global APP
    import http.server, threading
    here = os.path.dirname(APP); files = {n: open(here + "/" + n + ".AppImage", "rb").read() for n in ("old", "new", "bad")}
    offer = {}
    newer = subprocess.run([os.path.dirname(APP) + "/new.AppImage", "--version"], env=ENV, capture_output=True, text=True).stdout.strip()
    check("the pretend newer version says which it is", re.fullmatch(r"3\.9(-beta\d+)?", newer), newer)
    class Pretend(http.server.BaseHTTPRequestHandler):
        def log_message(self, *a): pass
        def do_GET(self):
            if self.path == "/releases":
                b = files[offer["file"]]; h = "0" * 64 if offer.get("wrong") else hashlib.sha256(b).hexdigest()
                out = json.dumps([{"tag_name": "v" + newer.replace("-beta", "-linux-beta"), "name": "Pretend", "prerelease": True, "draft": False, "body": "- One thing", "html_url": "https://github.com/Hexistic/Hexs-Library/releases/tag/x", "published_at": "2026-12-30T10:00:00Z",
                    "assets": [{"name": "Hexs-Library-x86_64.AppImage", "state": "uploaded", "size": len(b), "digest": "sha256:" + h, "browser_download_url": "http://localhost:48123/file"}]}]).encode()
            else: out = files[offer["file"]]
            self.send_response(200); self.send_header("Content-Length", str(len(out))); self.end_headers(); self.wfile.write(out)
    web = http.server.ThreadingHTTPServer(("localhost", 48123), Pretend); threading.Thread(target=web.serve_forever, daemon=True).start()
    ENV["HEX_UPDATES"] = "http://localhost:48123/releases"
    APP = write(HOME + "/My App's/Hexs-Library-x86_64.AppImage", files["old"], 0o755); same = lambda n: open(APP, "rb").read() == files[n]
    now = lambda: up(3) and call("state").get("up", {}).get("now")
    root = shelf(); p = start("--no-window"); check("it starts", up()); call("addfolder", path=root); quiet(150); g = call("state")["games"][0]; call("game", id=g["id"], note="keep me", rating=7); first, port = now(), base(); print("   version", first)

    offer.update(file="new", wrong=True); u = call("upcheck"); check("a newer version is found", (u.get("latest") or {}).get("version") == newer and not u["cannot"], u)
    call("upnow"); wait(lambda: call("upstate")["state"] == "idle", 90); u = call("upstate"); check("a file with the wrong checksum is refused", "checksum" in u["error"] and same("old"), u["error"])

    offer.update(file="bad", wrong=False); call("upcheck"); r = call("upnow"); check("an update begins", not r.get("error"), r)
    back = wait(lambda: now() == first and call("upstate")["error"], 150, 1); check("a version that crashes is taken back", back and "put back" in back and same("old"), back)
    check("with the library as it was", [x["note"] for x in call("state")["games"] if x["id"] == g["id"]] == ["keep me"])

    offer.update(file="new"); call("upcheck"); r = call("upnow"); check("the next one begins", not r.get("error"), r)
    done = wait(lambda: now() == newer, 150, 1); check("the new version is running", done and same("new"), now()); check("at the same address, for the window that waits", base() == port, base())
    s = call("state"); k = [x for x in s["games"] if x["id"] == g["id"]]; check("everything is still there", len(s["games"]) == 5 and k and k[0]["note"] == "keep me" and k[0]["rating"] == 7, k); check("and it says so", s["up"]["just"] == first, s["up"])
    check("it may run, and nothing is left behind", os.access(APP, os.X_OK) and wait(lambda: os.listdir(os.path.dirname(APP)) == [os.path.basename(APP)], 60, 1) and not os.path.exists(DATA + "/update"), os.listdir(os.path.dirname(APP)))
    log = DATA + "/errors.log"; check("nothing went wrong unseen", not os.path.exists(log), open(log).read()[:1500] if os.path.exists(log) else "")
    stop(p)


try: {"basics": basics, "window": window, "center": center, "retroarch": retroarch, "update": update}[PART]()
finally:
    for p in running:
        if p.poll() is None: stop(p)
print("\n%s: %d passed, %d failed" % (PART, passed, len(fails)) + "".join("\n  - " + f for f in fails), flush=True)
sys.exit(1 if fails or not passed else 0)
