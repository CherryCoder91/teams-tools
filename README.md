<p align="center">
  <img src="./TeamsTools/Resources/Icons/teams-tools-512.png" alt="Sublime's custom image" width="100px" height="100px"/>
</p>

<p align="center">
A small utility app for Windows that extends the functionality of MS Teams.
</p>
<p align="center">
 (Not an official MS project).
</p>

<hr>

## Teams Viewport

Teams Viewport shares a selected desktop area, which is useful for ultrawide monitors and presenting several applications without sharing the entire display. The output preserves the selected area's physical pixel resolution: a 1920 x 1080 selection produces a 1920 x 1080 share window, not a small downscaled preview.

1. Open Teams Viewport. Move and resize the purple selection frame over the desktop area you want to share.
2. In Teams, share **Teams Viewport - Share this window**, not **Teams Viewport - Select capture area**. The output is kept behind your working applications automatically; it does not need its own empty desktop space or a second monitor.
3. Move or resize the purple frame to change what is shared. The output follows the frame at 1:1 resolution, updating at approximately 15 frames per second.
4. Close the purple frame to stop sharing its content. Open Teams Viewport again to restart, then select the new share window in Teams.

Capture uses the Windows Magnification API with a 1:1 transform. Its local exclusion list omits the selection frame and output from their own source, preventing a mirror effect even when they overlap. The selection frame is also excluded from Windows capture. The output itself is not globally excluded, so Teams can capture it while it is behind other applications. Do not minimize the selection frame; the output displays a pause message until it is restored.

Requires Windows 10 version 2004 or later, or Windows 11. Run the build matching your Windows architecture (normally 64-bit). Capture requires a WDDM-capable graphics driver. Everything else visible inside the selected area is shared, including other applications and notifications. Protected content can appear black. Capture failures stop the viewport and display an error; reopen it to retry. Teams may still reduce transmitted resolution or quality based on its settings, bandwidth, and the recipient's viewing size; this tool no longer reduces the source to a small preview.

## Teams Alive

Use Teams tools to take back control of your teams availability status with 'Teams Alive'! When using MS teams your status is unreliable as it will automatically be set to away after a given time without user input and does not provide a way to disable automatic away status. Activating keep alive enforces the status you set in the teams user interface.

## Teams Tools UI

The UI of Teams Tools is small, clean and unobtrusive.

![Teams Tools | Teams Alive](./Documents/Images/TeamsToolsUIExample.png)

## Installation

Installation steps:

1. Download the [latest release](https://github.com/CherryCoder91/teams-tools/releases/tag/v1.0.1)
2. Copy to program files and run TeamsTools.exe. 
3. Pin Teams Tools to the task bar once running.
4. Profit.

<hr>

*Note: The app currently requests administrator permissions through its application manifest. Elevation does not enable transparent-window sharing; Teams Viewport now captures the selected desktop area explicitly.*