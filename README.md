# Notepads

A lightweight, modern text editor for Windows. Maintained by rsoyxihnark.

## Changes in this build

- **Insert key disabled completely**: plain Insert, Ctrl+Insert and Shift+Insert are all ignored, so overtype mode can never be toggled and accidental clipboard actions can't overwrite text. Use Ctrl+C, Ctrl+V and Ctrl+X.
- **Web search removed**: no "Search in web" menu item, no search engine settings, no search-related shortcuts or assets.
- **Spellchecking removed**: the "Highlight misspelled words" setting and the spellcheck/proofing context menu integration were removed; the editor never spellchecks.
- **Fully offline**: telemetry and analytics removed, and the `internetClient` capability was removed from the app manifest.
- **New defaults**: word wrap ON, line numbers OFF, background tint opacity 25%, accent color `#D701C8`.
- **Ctrl+W closes the last tab**: closing the last remaining tab exits the app instead of leaving or opening an Untitled tab.
- **Text direction**: right-to-left text direction removed entirely; the editor is always normal left-to-right text. Ctrl+L does nothing.
- **Ctrl+R reloads the open file** from disk.
- **No file size limit**: the 1 MB limit was removed; large files can be opened. Line/column tracking, line-number rendering and line-ending detection use cached offsets so large files stay responsive.
- **Change case**: right-click selected text and use *Change case* (UPPERCASE, lowercase, Title Case, Sentence case, tOGGLE cASE).
- **Turkish letters**: with a Turkish keyboard active, *Change case* turns i into İ and I into ı.
- **Markdown opens in preview**: `.md` files open directly in a full-window rendered preview, with no side-by-side split.
- **Back to the editor**: click *Preview on* at the top right, or press **Alt+P**, to switch between the preview and the plain editor.
- **Keyboard in the preview**: move a text cursor with the arrow keys, Ctrl+arrows, Home, End and Page Up or Down, and hold Shift to select text.
- **Mouse in the preview**: drag to select across paragraphs, lists, tables and code blocks, and copy it all at once.
- **Markdown preview**: code blocks and inline code use theme-aware colors with borders, and tables render correctly with any line-ending style.
- **Code highlighting**: fenced code blocks recognize common language aliases (C++, Python, C#, JavaScript, TypeScript, shell, YAML, Markdown) for syntax highlighting.
- **Encodings**: Korean (Johab, code page 1361) added to the encoding list, with an automatic fallback on Korean Windows when detection fails.
- **Right-click Edit opens Notepads**: `.txt`, `.bat` and `.cmd` files are recognized as supported editor file types.
- **Set up by Notepads Setup**: right-click -> *Edit* on a `.txt`, `.bat` or `.cmd` file opens it in Notepads instead of Windows Notepad, and double-click still opens or runs the file normally.
- **File access**: right-click *Edit* needs no permission. `notepads <file>` from another folder needs Notepads turned on under *Privacy & security > File system* in Windows, and Notepads tells you when it is off.
- **Word count**: the status bar shows how many words the file has, and how many of them are selected.
- **Toolbar**: *Sort A-Z* and *Remove duplicate lines* sit under the tabs and change only the lines you select, with *Compare Files* next to them.
- **Compare Files**: see the differences between two open tabs, or any two files you pick, side by side, and step through them one change at a time.
- **Select across lines in Compare Files**: drag over as many lines as you want on either side, and copy them with Ctrl+C.
- **Merge without surprises**: *Merge change* moves a change from one side to the other and leaves the tab modified; nothing is written to disk until you save.
- **Whole file names on tabs**: tabs widen to show long names when there is room.
- **Scrollbars that stay put**: scrollbars keep their full size whenever there is more to scroll, and clicking the mouse wheel scrolls the page.
- **Tabs that travel**: drag a tab out of the window to open it in a new one, unsaved text included, or right-click it for *Save As*.
- **Reopen closed tabs**: Ctrl+Shift+T brings back the last closed tab, unsaved text included, and each press goes one tab further back.
- **New tabs name themselves**: an unsaved tab takes its name from its first line, and *Save* suggests the same name.
- **Create from the command line**: `notepads <file>` offers to create a file that doesn't exist yet.
- **Local images and links**: the Markdown preview shows images stored on your PC and opens links to local files.
- **Markdown in the New menu**: right-click in File Explorer and choose *New* -> *Markdown Document*.
- **Safer saving**: Notepads warns before it saves text an encoding can't hold, and keeps null characters as they are.
- **English only**: all translation files and the language selector were removed; the interface is plain English.
- **Settings navigation always expanded**: the Settings section list is fixed open with titles visible; the collapse toggle was removed.
- **Clean branding**: copyright headers, credits and external links were removed.

## Install

The release contains one file, `Notepads-Setup-<version>.exe`.

1. Run it and approve the Windows prompt. If SmartScreen stops it, choose *More info*, then *Run anyway*.
2. Setup trusts the release's own certificate, installs Notepads with the Windows components it needs and sets up right-click *Edit*.

To remove Notepads together with its right-click *Edit* and its certificate, run `Notepads-Setup-<version>.exe /uninstall`.

The package identity is `rsoyxihnark.Notepads` and it installs as **Notepads**.
