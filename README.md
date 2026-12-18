# ExpandedHotbars Plus

This is a plugin for FFXIV/Dalamud that allows you to create and manage an unlimited number of additional hotbars built into the games native ui!

You can manage various show conditions to make certain bars only appear in certain places in the game, or when playing certain jobs, or many many other conditions!

## Kaldigo fork

This fork is maintained at [kaldigo/ExpandedHotbars](https://github.com/kaldigo/ExpandedHotbars),
based on [MidoriKami/ExpandedHotbars](https://github.com/MidoriKami/ExpandedHotbars).
Upstream authorship and the existing license are retained.

Add this custom repository in `/xlsettings` â†’ Experimental â†’ Custom Plugin Repositories:

```text
https://raw.githubusercontent.com/kaldigo/DalamudPlugins/main/pluginmaster.json
```

Then search for **ExpandedHotbars Plus** in `/xlplugins`. This fork uses the distinct
internal identity `ExpandedHotbarsPlus`; Dalamud blocks custom repositories from
replacing the official `ExpandedHotbars` identity. Disable the upstream plugin
before enabling this fork, since their commands and hotbars overlap. Settings are
stored separately; use the existing hotbar export/import controls to transfer
layouts from upstream. The original configuration is preserved.
The initial fork release is a development preview. In-game acceptance checks for
auto-close remain pending.

### Encore preset bars

In a bar's **Extras** tab, add **Encore Presets** and enable it. Configure
**Favourites only**, a specific **Folder**, and whether to **Include subfolders**.
Favourites, icons and preset order come from Encore's saved configuration. Save
changes in Encore; the bar checks for updates once per second. Presets need an
enabled custom chat command in Encore. Left-click runs that command through
Encore, including its usual mod switching and conflict handling.

Game icons and custom images are supported, with a fallback for missing images.
Buttons become unavailable when Encore or their registered commands are unavailable.
Fill settings match Favourite Plugins: choose Left -> Right, Right -> Left,
Top -> Bottom or Bottom -> Top. Horizontal directions keep the configured width
and add rows; vertical directions keep the configured height and add columns.
Use **Add rows bottom to top** or **Add columns right to left** to reverse wrapping.
These settings are saved per bar and included in exports. Existing Encore bars
keep left-to-right fill with normal wrapping.
Encore Presets takes precedence over Favourite Plugins if both are enabled on one
bar. Disable it to return to saved hotbar actions. This option provides mouse
buttons; per-slot keybinds and drag/drop assignments are not supported in this mode.
No Encore settings are changed. Native icon layout, clicks, filter changes and
coexistence with Encore still need in-game acceptance testing.
Encore is optional: normal hotbars and other features work without it. If an
Encore bar is enabled without Encore, it has no usable preset buttons; disable
the Encore Presets option to restore that bar's saved actions.

### Optional centre filling and folder panels

Both options are off by default, preserving existing hotbars and saved layouts.
Enable **Fill from centre** in either **Encore Presets** or **Favourite Plugins**
to centre the occupied part of every row or column. Entries grow in the selected
fill direction and shift to keep the group centred on whole slots. If exact
centering would require half slots, right-to-left favours left, left-to-right
favours right, bottom-to-top favours up, and top-to-bottom favours down. For a
five-wide right-to-left row: one icon occupies slot 3; two occupy slots 2-3; three
occupy slots 2-4. Reverse wrapping still determines
the order of rows/columns. Turning centre filling off restores normal fill order.

In **Encore Presets**, enable **Browse folders in anchored panels** to replace
the flat descendant list with immediate child folders and direct presets. The
selected Encore folder is the root: selecting **Dances**, for example, shows
its subfolders rather than an extra Dances button. **All folders** starts at
Encore's root. Folder buttons follow Encore's saved folder order; presets retain
their saved order. Favourites-only filtering retains the folders leading to
matching presets. Folders without any enabled presets with valid custom commands
in their subtree are hidden, including folders emptied by the favourites filter.
If a level contains only one folder and no direct presets, it opens through that
folder automatically. Repeated single-folder levels are skipped; mixed levels
containing direct presets keep their folder buttons. Navigation still starts
inside the selected root and never includes unrelated branches.

Click a folder to open/close its contents; selecting a sibling closes the previous
branch. Horizontal subfolders use the same configured width as the parent;
vertical subfolders keep the configured height and add columns, ignoring the
width setting just like normal vertical bars. There is no added
background, outer padding or gap. Each level is centred on the parent bar and
follows its position, spacing and scale, like another row or column of that bar.
Horizontal bars prefer opening above;
vertical bars open inward, to the right for left-mounted bars or left when anchored
at the right. Panels flip or shift to stay inside the screen and avoid their
ancestors where space allows. Only lists too large for the available screen
space receive a compact page button. The configured primary dimension is retained
where it fits: width for horizontal fill, height for vertical fill.
Escape, clicking outside, selecting a preset, changing
filters, or hiding the owning bar closes the folder tree. **Close After Use**
still controls whether selecting a preset also disables the owning bar.

Folder browsing does not create saved hotbars or change Encore's settings. Turning
it off restores the existing **Include subfolders** option and its saved value.
It can be combined with centre filling or used independently. Native clicking,
dragging, global HUD scaling, overlapping game windows and edge placement still
need in-game acceptance testing; automated checks cover layout geometry,
navigation/filtering, paging and configuration compatibility.

Folder images are matched by name from `images/encore-folders/`; unknown folders
use a game-icon fallback. Repeated names share an icon. The shipped icons are
original imagegen artwork using non-explicit symbols, with prompts and export
provenance in `assets/encore-folder-icons/`. Preset icons continue to come from
Encore.

Encore preset and folder textures are retained in a shared, session-long cache
after first use. Reopening a branch reuses the loaded texture instead of waiting
for another decode/upload. Source checks can replace a changed texture while
existing buttons retain their own safe references. Cached textures are released
when ExpandedHotbars Plus unloads.

### Local setup

Install the .NET 10 SDK and Dalamud API 15 development references. The normal
XIVLauncher development directory is detected automatically; for a different
location, set `DALAMUD_HOME` to the directory containing `Dalamud.dll`.

```powershell
git submodule update --init --recursive
dotnet build ExpandedHotbars/ExpandedHotbars.csproj -c Release
```

The plugin output is in `ExpandedHotbars/bin/Release`. KamiToolKit stays pinned
to upstream's submodule commit. Keep feature changes in the plugin where possible
so dependency updates remain straightforward.

### Keeping up with upstream

The local `upstream` remote points to the original project; `origin` points to
`kaldigo/ExpandedHotbars`. The published default branch is `master`. Use merge
commits for upstream updates to preserve shared ancestry and our changes.

The **Check upstream updates** workflow checks upstream `master` daily at 06:23 UTC
and can also be run manually. It merges updates into `codex/upstream-sync`, builds
the result, and opens or updates a pull request against the destination's default
branch. It automatically merges routine updates after the build, configuration
regressions, merge-policy regressions and release-package validation pass. Successful
routine merges queue the release workflow automatically. The existing update branch is reused without force pushes;
reserve it for updates.

Automatic classification reviews exact source syntax, rather than blocking every
file we have touched. Cleanly merged documentation, untouched condition
implementations, numeric-only upstream version increases and existing C# method
bodies outside protected integration points may qualify. The syntax reviewer also
protects helpers/data referenced transitively by our feature code, even in other
files. It uses the parser bundled with the .NET SDK; proposed code is parsed as
data during review, not executed.

Changes to protected members, saved fields, signatures, imports, type declarations,
constructors, preprocessor branches, native/unsafe code, reflection, dependencies,
SDKs, submodules, publishing, build configuration, workflows, policy tools, icons,
new/deleted source files and unknown paths still require manual review. An absent
or uncertain syntax review stops automatic approval. See
[the exact review boundary](docs/upstream-automation.md) for examples and limits.

The upstream project file is kept unchanged. Fork identity/assets are declared in
`Directory.Build.props` and `Directory.Build.targets`, and release builds receive
the independently planned version. A Version-only edit cannot hide another
project change. Fork settings and UI/helper bodies live in separate partial files,
leaving small integration calls in shared source.

Classification includes both the incoming upstream diff and the complete proposed
merge. Extra edits on the update branch cannot qualify as routine. The policy and
merge tools are copied from the trusted default branch before merging upstream.
Each PR explains the classification and links to the validation run. Conflicts
and proposals changing workflow files stop before any push. The failed run
summary lists the affected files and both commits for manual review. Build or
test failures are reported on the proposal PR and leave it unmerged.

The workflow advances the default branch only to the exact tested merge commit,
using a regular fast-forward push. It checks both branch tips and the bot-created
PR's identity first; a concurrent default-branch update is rejected by Git as well.
There are no force pushes, automatic review approvals or branch-protection bypasses.
GitHub marks the PR merged when its head lands. If branch protection is added later,
it can block this push and the workflow will stop for review.

For manual update PRs, use a merge commit rather than squash or rebase to retain
upstream ancestry. Native click/keybind behavior still needs in-game testing;
the automated configuration regressions do not start the game or native UI.

Repository setup for this workflow:

1. Put these workflows on the destination's default branch and enable GitHub Actions.
2. Under **Settings â†’ Actions â†’ General â†’ Workflow permissions**, allow GitHub Actions
   to create pull requests. Repository or organization policies must also allow this.
3. Run **Check upstream updates** manually once to verify repository permissions.

The built-in repository token is used; no personal access token is required.
GitHub suppresses push workflows from that token; PR workflows may require approval,
so the sync workflow builds the merged source itself before pushing. The separate
**Build fork** workflow builds normal pushes and pull requests and stores development
artifacts. GitHub may delay scheduled runs or disable schedules in inactive public
repositories; manual runs remain available.

The inherited **Update Dalamud Plugin Repository** workflow is restricted to the
original author's repository. Pushing a four-part version tag such as `v1.0.1.1`
runs **Release fork** manually; routine upstream merges dispatch it automatically.
It rebuilds the exact source, checks eligibility and regressions, allocates a newer
four-part DLL version, packages and validates assets, publishes a preview release,
and updates this repository's standalone `pluginmaster.json` only after assets are
public. The central
[DalamudPlugins](https://github.com/kaldigo/DalamudPlugins) feed refreshes hourly.

Publishing uses the shared version planner and publisher in DalamudPlugins. Draft
releases can resume after failures; published artifacts are immutable. Re-running
an already-published source repairs its source feed without allocating another
version. The daily upstream check also retries publication for its most recent
routine merge, including when no new upstream commits are available. Older source
and feed versions cannot replace a newer publication. Sensitive/manual merges do
not queue automatic releases. Development-preview status is preserved.

### Icon

The fork's icon matches the other Hotbar Tools icons: six hotbar slots and a plus
sign, with a green-to-magenta gradient and a rounded border on charcoal black.
The generated original and generation prompt are in `assets/icons/`; the 512x512
plugin export is `ExpandedHotbars/images/icon.png` and is copied into build output.
The plugin manifest points to this icon in the fork's published source.

### Hotbar visibility commands

- `/exhotbar hideall` disables every ExpandedHotbars Plus bar.
- `/exhotbar showonly <hotbar name>` enables the named bar and disables all others.
- `/exhotbar toggleonly <hotbar name>` disables all other bars and toggles the
  named bar. If it was open, all bars end up closed; if it was closed, only it opens.
  For example, `/exhotbar showonly Dance Menu`. Names are case-insensitive;
  spaces in a name do not require quotation marks. If names are duplicated, the
  first matching bar is kept. A missing or unknown name leaves all bars unchanged.
- `/exhotbar show <hotbar name>` and `/exhotbar toggle <hotbar name>` reopen bars.

`/expandedhotbars` supports the same arguments. These commands can be used in
macros, save the Enabled settings, and affect only this plugin's bars. Existing
show conditions still apply to the bar opened by `showonly` or `toggleonly`.

### Close after use

Each hotbar's Config tab has a **Close After Use** checkbox, off by default.
When enabled, activating a populated slot by mouse click or keybind invokes its
action and then closes that hotbar. Activation attempts also close the bar when
the game rejects the action, for example because it is on cooldown. Empty slots
and dragging actions do not close the bar. Other hotbars are unaffected.

Closing clears the bar's **Enabled** setting and saves it. Reopen the bar using
`/exhotbar show <hotbar name>`, `/exhotbar toggle <hotbar name>`, or its **Enabled**
checkbox. Existing show conditions still apply when reopening. With **Allow Clicking
Actions** off, keybinds can still activate actions and close the bar.

The activation adapter is part of this plugin; KamiToolKit is unchanged.

In-game acceptance checks (pending):

- With the option off, actions leave the bar open by click and keybind.
- With it on, a populated slot runs its action and closes only its own bar by
  click and keybind, including an action currently on cooldown.
- Empty slots and drag-and-drop do not close the bar.
- Reopening with `show`, `toggle`, or **Enabled** allows another activation.
- Keybind activation still closes the bar with **Allow Clicking Actions** off.
- Extra features that hide native hotbars restore them when the bar closes.
- After reloading, the option and the bar's closed state are retained. Existing
  configurations without this option continue to leave bars open after use.

## Precise positioning

Select a hotbar in the configuration window and edit **Position X / Y** to move it
precisely. X increases to the right; Y increases downward. Changes apply immediately
and save when you finish editing. Mouse dragging remains available through
**Enable Moving**. An explicit position of (0, 0) is supported.

## Favourite plugin hotbars

Select a bar, open **Extras**, add **Favourite Plugins**, and enable it. Favourite
plugins in the Dalamud installer populate that bar automatically, grouped by install
repository and sorted alphabetically within each group. The default Dalamud
repository comes first; custom repositories follow alphabetically by their install
feed URL. Each actual repository is a separate group, including feeds from the same
publisher. Installed favourites retain their install origin for this grouping.
Dalamud itself is always the first slot in the selected fill direction: left-click
opens the main plugin list, and right-click opens Dalamud settings. Its logo uses
the same rounded icon treatment. It remains available even with no favourites.
The list refreshes about once per second while the bar is visible. Installed but
disabled favourites remain visible as dimmed icons; enable them in Dalamud to use
their buttons. Plugins with neither an Open nor Settings button are also dimmed.

Left-click invokes the installer's **Open** action; right-click invokes **Settings**.
If only one action exists, either click invokes it. The bar's **Allow Clicking
Actions**, **Close After Use**, scale, position and spacing still apply. Plugin
slots use the same icons as the installer, with rounded action-style corners.

Use **Configure** on the feature to choose its fill direction:

| Direction | Fixed dimension | Automatic growth |
| --- | --- | --- |
| Left -> Right | Configured width | Rows, filling each row from the left |
| Right -> Left | Configured width | Rows, filling each row from the right |
| Top -> Bottom | Configured height | Columns, filling each column from the top |
| Bottom -> Top | Configured height | Columns, filling each column from the bottom |

The automatic grid does not overwrite saved dimensions, actions or keybinds.
Disabling or removing the feature restores the ordinary bar. Use one Favourite
Plugins feature per bar; if duplicates are imported, the first enabled one wins.

Favourites and installer icons currently require a small compatibility adapter for
Dalamud's internal APIs. If those change, the feature reports that it is unavailable
and logs the problem. Plugin launching itself uses the public Dalamud API. In-game
acceptance testing of this feature remains pending; automated checks cover layouts,
click fallbacks, export/import compatibility and icon corner masking.

### Packaged hotbar icon overrides

The bundled icon set covers Dalamud and all 93 plugins in the installed-plugin audit
of 5 December 2026, including plugins that have not yet been favourited. Each is a generated
reinterpretation of its original icon using native utility/menu icons as the visual
style reference, with simple raised symbols and quiet background colours shared by artwork family.
The cyan/magenta Kaldigo set shares indigo, the matching coral Punish-style set
(including AutoDuty) shares brown, and the Reborn ring pair shares green. These
artwork families retain recognizable foreground symbols; AutoHook shares the
Puni.sh brown field. Colour references and membership are recorded in
`assets/icon-overrides/style-families.json`. The Lalalazy helpers share green and use
large food, coin or journal symbols with small sleeping-character corner badges.
The purple Nightmare utility emblems share violet. Simple Tweaks retains cyan/red
on slate, separate from the Kaldigo palette. Dalamud uses a white background.
Ice's plugins use icy blue/cyan with white accents on shared charcoal, based on the
artist's source icons, including Explorer's Icebox and Ice's Cosmic Exploration.
A common rounded-corner mask is applied
in game, including to the original installer icons used as fallbacks.

Overrides are isolated to these hotbar slots. They do not change plugin identities
or the icons shown in Dalamud's installer. Missing, unsupported or unreadable
overrides fall back to the original installer icon automatically.

To extend the set, add `ExpandedHotbars/images/plugin-overrides/<InternalName>.png`,
using the exact Dalamud internal plugin name, then update that directory's
`manifest.json` with its source reference and SHA-256. Keep matching source credits
in `CREDITS.md`. PNG artwork should be square, with the intended background already
painted in. The plugin scales it to an 80-pixel texture and applies the hotbar mask;
avoid adding a second rounded frame or transparent outside margins. Reload the
plugin after changing a packaged image.

The [icon review sheet](assets/icon-overrides/preview.png) includes 40-pixel previews.
Generation prompts are saved in `assets/icon-overrides/prompts.json`. These images
were created with the built-in image generator using the original plugin icons and
a style reference sheet extracted locally from the game; the game reference sheet
is not redistributed in this repository.

The Kaldigo icon family includes the AutoRetainer fork bell, Questionable's branching
route arrows and a distinct Steward inventory/checkmark emblem. Hotbar overrides
still resolve by internal plugin name; AutoRetainer and Questionable retain their
shared identities and use the Kaldigo artwork in this set.

### HUD Manager sharing integration

The development source includes a versioned sharing bridge for the Kaldigo HUD Manager fork. HUD Manager can include all expanded bar configurations in a shared export and import adjusted copies. Extra bars use overlay pixel coordinates, so their geometry conversion does not apply vanilla global UI scaling twice. Imports validate dimensions, bounded slot totals, supported conditions/extras and finite scales before creating native nodes. They create new GUIDs and unique names, preserve existing bars, save synchronously and start the new bars disabled for keybind/condition review. No hotbar action is invoked by importing. This source change requires a new build of both plugins; native UI acceptance testing remains pending.
