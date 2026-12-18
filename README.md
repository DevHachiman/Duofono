<h1 align="center">Duofono</h1>

<p align="center">
  <strong>Mix your microphone and one app into a single audio input.</strong><br>
  Turn up what others hear without changing the volume in your headphones.
</p>

<p align="center">
  <a href="https://github.com/DevHachiman/Duofono/releases/latest/download/Duofono.exe"><strong>Download Duofono.exe</strong></a>
  &nbsp; · &nbsp; Windows 11 x64 &nbsp; · &nbsp;
  <a href="https://github.com/DevHachiman/Duofono/releases/latest">Release notes</a>
</p>

<p align="center">
  <img src="docs/mixer.png" alt="Duofono mixer with separate microphone and application controls, live meters and source boost" width="600">
</p>

## Get started

1. **Install [VB-CABLE](https://vb-audio.com/Cable/)** once. Extract the driver package, run the x64 setup as administrator and restart Windows. Keep your headphones as the default output.
2. **Open [Duofono.exe](https://github.com/DevHachiman/Duofono/releases/latest/download/Duofono.exe)** and select your microphone and source. If an app is missing, play some audio in it and click **Refresh**.
3. **Check the mix** with **Test 7 seconds**. Pause the source when prompted to hear the recording. The clip stays in memory and is discarded after playback or cancellation.
4. **Select CABLE Output** as the microphone in the receiving app, then click **Start sharing** in Duofono.

**Sharing a browser?** All its tabs can be heard. Keep your call in a separate app to avoid echo.

<details>
<summary><strong>Compact view and tray controls</strong></summary>

<p><img src="docs/compact.png" alt="Compact mixer with microphone, source and boost sliders" width="412"></p>

Pin the mixer above other windows or click **X** to hide it. Sharing continues in the system tray. Right-click the tray icon to stop sharing or quit.

</details>

<details>
<summary><strong>Build from source</strong></summary>

On Windows 11 x64, run `build.cmd` from the repository root. It uses the .NET Framework compiler and WPF included with Windows. The executable is written to `build\Duofono.exe`.

Run `build.cmd test` to check mixing, settings, and interface layouts. The previews use simulated levels.

</details>

[MIT License](LICENSE)
