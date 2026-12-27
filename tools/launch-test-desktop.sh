#!/usr/bin/env bash
# Opens the packaged app (tools/package-desktop.sh) on a real desktop and uses it like someone would: images
# compressed, the before/after view opened by a double-click then with Enter, and closed with Escape, one more image
# given to a second launch. Fails when the app doesn't start, crashes, or a window doesn't show (on macOS, the splash
# too). Screenshots and logs go to artifacts/launch-test/.
#
#   macOS    bash tools/launch-test-desktop.sh
#   Linux    xvfb-run -a -s "-screen 0 1280x900x24" bash tools/launch-test-desktop.sh
#            (needs xvfb, openbox, xdotool and imagemagick)
#
# Made for the CI: it takes screenshots of the whole screen, and moves the mouse.
set -euo pipefail

root=$(cd "$(dirname "$0")/.." && pwd)
out="$root/artifacts/launch-test"
work=$(mktemp -d)
mkdir -p "$out" "$work/images"
pid=

case "$(uname -s)" in
  Darwin) system=macos; settings="$HOME/Library/Application Support/SmashIt/settings.json" ;;
  Linux) system=linux; settings="${XDG_DATA_HOME:-$HOME/.local/share}/SmashIt/settings.json" ;;
  *) echo "Système non pris en charge : $(uname -s)."; exit 1 ;;
esac

screenshot() {
  if [ $system = macos ]; then screencapture -x "$out/$1.png"; else import -window root "$out/$1.png"; fi
}

finish() {
  status=$?
  [ $status -eq 0 ] || screenshot failure || true
  if [ -n "$pid" ]; then kill "$pid" 2> /dev/null || true; fi
  cp "$work"/*.log "$out/" 2> /dev/null || true
  if [ $status -ne 0 ]; then
    echo "--- Journal de l'app"
    cat "$work"/*.log 2> /dev/null || true
    if [ $system = macos ]; then
      find "$HOME/Library/Logs/DiagnosticReports" -name 'SmashIt*' -exec cp {} "$out/" \; 2> /dev/null || true
    fi
  fi
}
trap finish EXIT

# wait_for <seconds> <what> <command...>: until the command succeeds, as long as the app is alive.
wait_for() {
  local tries=$(($1 * 2)) what=$2
  shift 2
  while ! "$@"; do
    if [ -n "$pid" ] && ! kill -0 "$pid" 2> /dev/null; then echo "✖ L'app s'est arrêtée ($what)."; exit 1; fi
    tries=$((tries - 1))
    if [ $tries -le 0 ]; then echo "✖ $what : rien au bout du délai."; exit 1; fi
    sleep 0.5
  done
  echo "✔ $what"
}

# The same steps on both systems, from here on through these functions.
if [ $system = macos ]; then
  swiftc -O "$root/tools/launch-test-desktop.swift" -o "$work/desktop"
  windows() { "$work/desktop" windows "$pid"; }
  main_window() { windows | tail -n 1; } # front to back: the first window opened is the last one
  preview_open() { [ "$(windows | wc -l)" -ge 2 ]; }
  double_click() { "$work/desktop" doubleclick "$1" "$2"; }
  key() { case $1 in Return) set -- 36 ;; Escape) set -- 53 ;; Left) set -- 123 ;; esac; "$work/desktop" key "$1"; }
  title_bar=28 # part of the window's frame there
else
  find_window() { xdotool search --onlyvisible --name "$1" 2> /dev/null | head -n 1; }
  main_window() {
    local id X Y WIDTH HEIGHT
    id=$(find_window '^Smash It$') || true
    [ -n "$id" ] || return 0
    eval "$(xdotool getwindowgeometry --shell "$id" | grep -E '^(X|Y|WIDTH|HEIGHT)=[0-9-]+$')"
    echo "$X $Y $WIDTH $HEIGHT"
  }
  preview_open() { [ -n "$(find_window '^Before / after')" ]; }
  double_click() { xdotool mousemove "$1" "$2" click --repeat 2 --delay 80 1; }
  key() { xdotool key "$1"; }
  title_bar=0
  openbox > "$work/openbox.log" 2>&1 &
fi
main_open() { [ -n "$(main_window)" ]; }
preview_closed() { ! preview_open; }
images_done() { [ "$(find "$work/images" -type f | wc -l)" -ge 6 ]; } # three images and their three results
last_done() { [ "$(find "$work/images" -type f | wc -l)" -ge 8 ]; } # and the fourth

# 1. The app as downloaded, English, without the questions and the network of a first launch. Someone's own settings
#    are never touched.
if [ -e "$settings" ]; then echo "Réglages de Smash It déjà présents ($settings) : test prévu pour une machine vierge."; exit 1; fi
mkdir -p "$(dirname "$settings")"
echo '{ "Language": "English", "AskOutputLocation": false, "CheckForUpdates": false }' > "$settings"
images=()
for image in assets/branding/mascot-360.png assets/branding/icon-preview.png src/SmashIt.App/Assets/SmashIt-splash.png; do
  cp "$root/$image" "$work/images/"
  images+=("$work/images/$(basename "$image")")
done

# 2. Launch, with images to compress.
if [ $system = macos ]; then
  ditto -x -k "$root/artifacts/SmashIt-macos-arm64.zip" "$work"
  # Through Launch Services, like a double-click in the Finder.
  open --stdout "$work/app.log" --stderr "$work/app-errors.log" "$work/Smash It.app" --args "${images[@]}"
  program="$work/Smash It.app/Contents/MacOS/SmashIt.Desktop"
  started() { pid=$(pgrep -f "$work/Smash It.app/Contents/MacOS/SmashIt.Desktop" | head -n 1) && [ -n "$pid" ]; }
  wait_for 30 "L'app est lancée" started
  splash=$("$work/desktop" splash "$pid") || { echo "✖ L'écran de démarrage ne s'affiche pas."; exit 1; }
  screenshot 0-splash
  echo "✔ L'écran de démarrage s'affiche ($splash)"
else
  tar -xzf "$root/artifacts/SmashIt-linux-x64.tar.gz" -C "$work"
  program="$work/smash-it/SmashIt.Desktop"
  "$program" "${images[@]}" > "$work/app.log" 2>&1 &
  pid=$!
fi
wait_for 60 "La fenêtre principale est ouverte" main_open
wait_for 60 "Les trois images sont compressées" images_done
sleep 2 # the last thumbnail and texts
screenshot 1-main-window

# 3. Before/after: a double-click on the first row (its middle is about 82 points below the top of the content).
read -r x y width height <<< "$(main_window)"
echo "Fenêtre principale : ${width}×${height} en $x,$y"
double_click $((x + 300)) $((y + title_bar + 82))
wait_for 20 "La comparaison s'ouvre par un double-clic" preview_open
sleep 3 # both images decoded
screenshot 2-before-after
for _ in 1 2 3 4; do key Left; done
sleep 1
screenshot 3-before-after-moved
key Escape
wait_for 10 "Échap la ferme" preview_closed

# 4. The same with the keyboard only: the row still has the focus.
sleep 1
key Return
wait_for 20 "La comparaison s'ouvre avec Entrée" preview_open
key Escape
wait_for 10 "Échap la ferme encore" preview_closed

# 5. A second launch gives its file to the open window, and leaves.
cp "$root/assets/branding/mascot-360.png" "$work/images/second launch.png"
"$program" "$work/images/second launch.png" > "$work/second.log" 2>&1 &
second=$!
second_left() { ! kill -0 "$second" 2> /dev/null; }
wait_for 20 "Un second lancement laisse la main au premier" second_left
wait_for 30 "Son image est compressée dans la fenêtre ouverte" last_done
sleep 1
screenshot 4-second-launch
kill -0 "$pid" 2> /dev/null || { echo "✖ L'app s'est arrêtée."; exit 1; }
echo "✔ Smash It s'ouvre et fonctionne sur $system"
