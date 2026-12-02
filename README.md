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

1. Open Teams Viewport. Move and resize the purple selection frame over the desktop area you want to share. Its solid top toolbar shows the capture state: green **LIVE**, amber **PAUSED**, or purple **BLURRED**. Click the up-chevron inside the toolbar to hide the controls. A small down-chevron tab then appears with a matching status dot and a tooltip naming the state; click it to show the toolbar again. The external tab is hidden while the toolbar is expanded. Hiding controls does not pause capture or change the selected area. The toolbar starts collapsed whenever the viewport is opened; click the down-chevron tab to reveal it. **LIVE** means the local capture is updating; it does not detect whether Teams is broadcasting. Both the toolbar and tab are excluded from the share.
2. In Teams, share **Teams Viewport - Share this window**, not **Teams Viewport - Select capture area**. The output is kept behind your working applications automatically; it does not need its own empty desktop space or a second monitor. Open the viewport before opening Teams' sharing picker. If you have just restarted or updated the app, close and reopen the picker to refresh its window list.
3. Move or resize the purple frame to change what is shared. The output follows the frame at 1:1 resolution, updating at approximately 15 frames per second. During rapid resizing, the previous area remains live and visible to viewers; the new area and output size are applied after the frame is stable for about 200 ms. If you need privacy while changing the area, pause first.
4. Click **Pause** on the purple frame to freeze a snapshot of the shared output. A local **PAUSED** indicator confirms that changes behind the frame are no longer shared. You can move or resize the frame while paused; the shared image and its resolution stay frozen until you click **Resume**. Resuming uses the frame's current area without changing the Teams share target. The paused indicator and controls are not included in the shared image. This freezes the image, not any audio shared separately through Teams.
5. Click the **eye** button to **freeze and blur** the current shared image. The eye turns amber while blur is active and returns to lavender when off; it never has a strikethrough. The local badge reads **BLURRED**; new desktop changes are not shared. This is a blurred snapshot, not live blur. Click the **eye** button to remove blur: a previously live share resumes at the current selection, while a previously paused share returns to its original unblurred frozen frame. Pause/Resume is disabled while blurred. Blur is cosmetic, not guaranteed redaction; use Pause before opening sensitive information. Audio is unaffected.
6. Close the purple frame to stop sharing its content. Open Teams Viewport again to restart live, then select the new share window in Teams.

Capture uses the Windows Magnification API with a 1:1 transform. Its local exclusion list omits the selection frame and output from their own source, preventing a mirror effect even when they overlap. The selection frame is also excluded from Windows capture. The output itself is not globally excluded, so Teams can capture it while it is behind other applications. Do not minimize the selection frame; the output displays a pause message until it is restored.

Requires Windows 10 version 2004 or later, or Windows 11. Run the build matching your Windows architecture (normally 64-bit). Capture requires a WDDM-capable graphics driver. Everything else visible inside the selected area is shared, including other applications and notifications. Protected content can appear black. Capture failures stop the viewport and display an error; reopen it to retry. Teams may still reduce transmitted resolution or quality based on its settings, bandwidth, and the recipient's viewing size; this tool no longer reduces the source to a small preview.

## Teams Tools UI

The UI of Teams Tools is small, clean and unobtrusive.

![Teams Tools toolbar with Share area and Exit controls](./Documents/Images/TeamsToolsUIExample.png)

## Installation

Installation steps:

1. Download the [latest release](https://github.com/CherryCoder91/teams-tools/releases/tag/v1.0.1)
2. Copy to program files and run TeamsTools.exe. 
3. Pin Teams Tools to the task bar once running.
4. Profit.

<hr>

The app runs with the permissions of the process that launches it and does not request administrator access. Copying it into Program Files may still require administrator permission. Windows may block simulated input to applications running at a higher privilege level.