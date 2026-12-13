# Ringo

A tiny timer that lives in the system tray. The icon is a ring that fills up
as time runs out: blue the whole way, yellow in the last minute. Hover it to
see how much time is left.

![Icon states](docs/states.png)

*Idle · running · last minute · paused · timed break · open break · time's up*

It also has a Pomodoro mode: a work timer followed by a break. Give the break
a length and the next work session starts on its own when it's over; leave it
without one and the break lasts until you click the ring.

Runs on Windows 10/11 and Linux (x64).

## Using it

- **Left click** on the ring: pause / resume. During an open break it gets you
  back to work, with no timer running it opens *New timer*.
- **Right click**: the menu, with pause/resume, stop, skip break, new timer,
  start at login, sound on/off.
- When a timer or a break ends you get a small popup in the bottom-right
  corner and a short sound. The popup shows up even with Do Not Disturb on.

The interface is in English, or Italian when the system language is Italian.
Set `RINGO_LANG=en` or `RINGO_LANG=it` to force one.

## Install

Grab the files from the [latest release](../../releases/latest).

**Windows** — `ringo-x.y.z-setup-win-x64.exe` installs for the current user,
no admin rights needed. There's also a zip with a single portable `Ringo.exe`.
On Windows 11 the icon is moved out of the hidden icons area the first time
it runs, so it sits on the taskbar next to the others.

**Arch Linux**

```sh
yay -S ringo-bin          # from the AUR
# or the package attached to the release
sudo pacman -U ringo-x.y.z-1-x86_64.pkg.tar.zst
```

**Debian / Ubuntu** — `sudo apt install ./ringo_x.y.z_amd64.deb`

**Fedora / openSUSE** — `sudo dnf install ./ringo-x.y.z-1.x86_64.rpm`

**Anything else** — unpack `ringo-x.y.z-linux-x64.tar.gz` and run `./ringo`.

### Linux tray support

Ringo uses the StatusNotifierItem tray (the one KDE Plasma, Xfce, Cinnamon,
waybar and most panels speak). On GNOME you need the
[AppIndicator extension](https://extensions.gnome.org/extension/615/appindicator-support/).
Sounds are played with `pw-play` or `paplay` if one of them is installed.

## Building

You need the .NET 10 SDK.

```sh
dotnet run --project src/Ringo
dotnet test
```

The icons in `src/Ringo/Assets`, `packaging/linux` and `docs` are drawn by
the same code as the tray icon. After changing `RingIcon.cs`, regenerate them
with `dotnet run --project tools/IconGen`.

## Releasing

Everything is done by the `Release` workflow:

```sh
git tag v1.2.0
git push origin v1.2.0
```

or run *Release* from the Actions tab and type the version. It runs the tests,
then builds the Windows installer and zip, the Linux tarball, the `.deb`,
`.rpm` and Arch `.pkg.tar.zst`, a `PKGBUILD` for the AUR, and publishes them
all as a GitHub release with generated notes.

To also push the update to the AUR, add these repository secrets:
`AUR_USERNAME`, `AUR_EMAIL` and `AUR_SSH_PRIVATE_KEY` (a key registered on
your AUR account). Without them that step is skipped.

## License

MIT
