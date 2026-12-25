: <<'BATCH'
@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "GITEXE=git.exe"
where git.exe >nul 2>&1
if errorlevel 1 (
  set "GITEXE="
  for /d %%D in ("%LOCALAPPDATA%\GitHubDesktop\app-*") do if exist "%%~fD\resources\app\git\cmd\git.exe" set "GITEXE=%%~fD\resources\app\git\cmd\git.exe"
)
if not defined GITEXE (
  echo Git not found. No changes made.
  pause
  exit /b 1
)
"%GITEXE%" -c "alias.fixbarberhp=!bash -s" fixbarberhp < "%~f0"
if errorlevel 1 (
  echo STOPPED. Check the message above.
) else (
  echo OK. Remove FixBarber.cmd and click Continue merge in GitHub Desktop.
)
pause
exit /b
BATCH
set -eu
fail() { echo "STOP: $*" >&2; exit 1; }
p=Assets/Prefabs/Enemy/Barber.prefab
[ "$(git branch --show-current)" = Mobile ] || fail "Expected Mobile branch."
[ "$(git rev-parse -q --verify MERGE_HEAD)" = cb4d9ac21d57f468f24b1a22b2385f7297a4663b ] || fail "Not the expected HP merge."
[ "$(git rev-parse -q --verify ":1:$p")" = 7c75cf6a9d49c1bae95f5f2844c9c68bf2211333 ] || fail "Unexpected base."
[ "$(git rev-parse -q --verify ":3:$p")" = 1ddab2f7fcd7c780782e14ca427aa303bfb70b26 ] || fail "Unexpected incoming file."
[ -f "$p" ] && [ ! -L "$p" ] || fail "Missing prefab."
d=$(mktemp -d "$(git rev-parse --git-dir)/barber-backup.XXXXXXXX")
echo "Backup: $d"
cp "$p" "$d/working.prefab"
git show ":2:$p" > "$d/local.prefab"
git show ":3:$p" > "$d/incoming.prefab"
awk '
function allowed(s) {return s ~ /^  m_(AnchoredPosition|SizeDelta|HorizontalAlignment|VerticalAlignment|RaycastTarget|SortingOrder|UiScaleMode|ReferenceResolution|ScreenMatchMode): /}
function key(s) {sub(/:.*/, "", s);return s}
FNR==NR {sub(/\r$/, ""); if(allowed($0)) known[$0]=1;next}
{line=$0; sub(/\r$/, "", line)}
/^<<<<<<< / {if(mode) exit 1; mode=1;n=0;j=0;next}
/^\|\|\|\|\|\|\| / {if(mode!=1) exit 1;mode=2;next}
/^=======\r?$/ {if(mode!=1 && mode!=2) exit 1;mode=3;next}
/^>>>>>>> / {if(mode!=3 || n!=j || !n) exit 1;mode=0;count++;next}
mode && !allowed(line) {exit 1}
mode==1 {keys[++n]=key(line);next}
mode==2 {next}
mode==3 {if(!(line in known) || keys[++j]!=key(line)) exit 1}
{print}
END {if(mode || !count)exit 1}
' "$d/incoming.prefab" "$d/working.prefab" > "$d/resolved.prefab" || fail "Conflict outside matching UI fields. Original kept."
for y in -120 -30; do
  grep -Fq "m_AnchoredPosition: {x: 432, y: $y}" "$d/resolved.prefab" || fail "Position check failed."
done
cmp -s "$p" "$d/working.prefab" || fail "File changed during processing."
cp "$d/resolved.prefab" "$p"
git add -- "$p" || { cp "$d/working.prefab" "$p"; fail "Could not stage prefab."; }
echo "Barber.prefab resolved and staged. No commit or push."
