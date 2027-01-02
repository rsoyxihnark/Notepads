# Changelog

## 2.6.15

- Fixed Notepads Setup waiting about 30 seconds on updates when a leftover Notepads process was still running in the background

## 2.6.14

- Fixed Ctrl+F doing nothing in the Markdown preview; it now finds, highlights and scrolls to the match
- Fixed .md files not showing the Notepads icon or Notepads in the Open with list

## 2.6.13

- Fixed Ctrl+W not closing the tab in Compare Files after clicking an empty spot, such as the space below the text
- Fixed keyboard shortcuts doing nothing after clicking an empty spot in Compare Files, Preview text changes, the toolbar or the status bar

## 2.6.12

- The X that closes a tab is bigger, and clicking anywhere at the right end of the tab now closes it
- Fixed the X that closes a tab turning black under the mouse in the dark theme, it now shows white on your accent color

## 2.6.11

- Fixed Ctrl+C sometimes doing nothing in Compare Files and Preview text changes after selecting text by dragging the mouse

## 2.6.10

- Fixed the arrow keys doing nothing in the Markdown preview after selecting text by dragging the mouse
- Fixed Ctrl+C not copying text selected by dragging the mouse in the Markdown preview
- Removed Print and Print All from the main menu, while Ctrl+P and Ctrl+Shift+P still print
- Notepads Setup now works only on x64 PCs, x86 and ARM64 are no longer included

## 2.6.9

- Removed Open Recent from the main menu, so Notepads no longer keeps a list of the files you opened or saved

## 2.6.8

- Notepads Setup now closes by itself when the installation finishes, without a message to click away

## 2.6.7

- Notepads Setup no longer opens Notepads by itself when the installation finishes

## 2.6.6

- Fixed blocks of the selection color staying on other text in the Markdown preview after the selection changed

## 2.6.5

- Fixed the dark, jagged line around the edges of the Preview on and Preview off button, with or without the mouse over it

## 2.6.4

- Fixed the arrow keys not moving the text cursor or clearing the selection after selecting text in the Markdown preview
- Fixed the edges of the Preview on button looking pixelated
- The Preview on button no longer gets a white outline under the mouse, its color changes slightly instead

## 2.6.3

- Fixed Notepads Setup taking minutes when Notepads was still running in the background during an update
- Notepads Setup now closes open Notepads windows first, so Notepads can ask you to save unsaved text before the update

## 2.6.2

- Fixed files opened from the command line showing an empty Untitled.txt when Windows doesn't let Notepads read them
- Notepads now tells you when Windows blocks a file opened from the command line, and Open Settings takes you to the right switch
- Fixed files opened from the command line leaving a Notepads process in memory each time Notepads was already open

## 2.6.1

- Fixed right-click Edit failing with "Windows cannot access the specified device, path or file" on files inside a hidden folder
- Fixed right-click Edit doing nothing on hidden files
- Fixed right-click Edit leaving a Notepads process running in the background when Notepads was already open

## 2.6.0

- Added Ctrl+Shift+T, which reopens the last closed tab in its old place, together with any unsaved text it had
- Pressing Ctrl+Shift+T again goes further back, up to the last 20 tabs closed in that window
- Dragging the mouse in Compare Files and Preview text changes now selects text across lines, on the side where you start
- Compare Files and Preview text changes now scroll by themselves while you drag a selection past the top or bottom edge
- Ctrl+A in Compare Files and Preview text changes now selects all the text on the side you last clicked, and Ctrl+C copies it

## 2.5.1

- Fixed Ctrl+Shift+Up and Ctrl+Shift+Down scrolling the Markdown preview instead of selecting up to the previous or next block

## 2.5.0

- Dragging the mouse in the Markdown preview now selects text across paragraphs, lists, tables and code blocks
- The Markdown preview now scrolls by itself while you drag a selection past its top or bottom edge
- Triple-clicking in the Markdown preview now selects the whole paragraph, and Shift+click extends the selection
- Right-clicking the Markdown preview now offers Copy for everything selected and Select All for the whole file
- Fixed the text cursor in the Markdown preview jumping when you click its scrollbar

## 2.4.0

- Scrollbars now always stay at full size when there is more to scroll, including the ones under code blocks in the Markdown preview
- Clicking the mouse wheel now scrolls the Markdown preview and Compare Files by moving the mouse, as it does in the editor
- Added a Preview on and Preview off button at the top right for Markdown files, which does the same as Alt+P
- Added a text cursor to the Markdown preview, moved with the arrow keys, Ctrl+arrows, Home, End, Page Up and Page Down
- Added selecting text with the keyboard to the Markdown preview, by holding Shift while moving or pressing Ctrl+A, and Ctrl+C copies it
- Esc in the Markdown preview now clears the selected text first, and returns to the editor when nothing is selected
- Fixed the white border around the Markdown preview when a file is opened
- Fixed the scrollbar covering the last line of a code block in the Markdown preview

## 2.3.0

- Compare Files and Preview text changes have a new look, with line numbers, wrapped lines and changes colored for both the dark and light theme
- Compare Files now marks the exact words that differ in a changed line
- Added Previous change and Next change to Compare Files, with a count of all the changes
- Added Merge change to Compare Files, which puts a change from one side into the other and leaves the tab modified until you save it yourself
- Added Merge change to Preview text changes, which puts the saved text back for just that change
- Added a strip at the right edge of Compare Files that shows where the changes are, and clicking it takes you there
- Added Copy to each side of Compare Files, which copies all the text on that side
- Text in Compare Files and Preview text changes is now selected one line at a time
- Tabs now widen to show long file names in full when there is room

## 2.2.0

- Added Compare Files to the toolbar, next to Remove duplicate lines
- Compare Files now starts with your open tabs already chosen, and Browse still lets you pick any other file
- Compare Files now shows the full path of both files instead of cutting it off
- Compare Files and Preview text changes now load long files as you scroll, so in files over 500 lines you can only select text near the screen
- Fixed Notepads freezing when Compare Files or Preview text changes opened a large file
- Fixed the text staying small in the corner of the window after Exit Compact Overlay with a large file open
- Fixed the delay when switching to Compact Overlay with a large file open

## 2.1.0

- Added a toolbar under the tabs with Sort A-Z and Remove duplicate lines, both working only on the lines you select
- Sort A-Z puts the selected lines in alphabetical order and leaves every other line where it is
- Remove duplicate lines keeps the first copy of each repeated line in the selection and tells you how many it removed
- Added Compare Files to the main menu, which shows two files side by side with their differences marked
- Dragging a tab out of the window now opens it in a new window, unsaved text included
- Dropping a tab on the desktop or a folder now opens it in a new window instead of copying its file there
- Added Save As to the right-click menu of a tab
- Opening a file that doesn't exist from the command line now offers to create it
- The Markdown preview now shows images stored on your PC and opens links to local files
- A new tab is now named after its first line, and Save and Rename suggest that name
- Added Markdown Document to the New menu in File Explorer
- Notepads now warns you before saving a file whose encoding can't hold every character, and offers to save it as UTF-8
- Fixed the text after a null character being lost when a file was opened and saved
- Fixed a tab and its unsaved text missing after a restart when its backup failed
- Fixed unsaved text coming back after a restart with question marks for characters its encoding can't hold
- Fixed the date and time being added to files whose first line only starts with .LOG
- Fixed Open Recent not listing files opened in another Notepads window

## 2.0.0

- Notepads now installs as its own package, rsoyxihnark.Notepads, published by rsoyxihnark
- Notepads now installs with Notepads Setup, one file that brings its own certificate and the Windows components Notepads needs
- Notepads Setup makes right-click Edit on .txt, .bat and .cmd files open Notepads instead of Windows Notepad
- Double-clicking a .txt, .bat or .cmd file still opens or runs it as it did before Notepads Setup
- Running Notepads Setup with /uninstall removes Notepads, its right-click Edit and its certificate
- Files opened from the command line or with right-click Edit can now be read from any folder
- Removed the original credits and external links from the About page
- Notepads is now English only, and Language Preferences is gone from Settings
- Removed all telemetry, so Notepads sends no usage data anywhere
- Removed Search in web from the right-click menu, along with its Ctrl+E shortcut and the Default Search Engine setting
- Notepads no longer has permission to use the internet
- Removed spellchecking, so the editor never underlines misspelled words
- Removed the Highlight misspelled words setting from the Spelling section of Settings
- Removed spelling suggestions from the right-click menu
- Wrap word is now on by default
- Display line numbers is now off by default
- Background Tint Opacity now defaults to 25%
- The accent color now defaults to #D701C8 instead of Use my Windows accent color
- The Insert key now does nothing alone or with Ctrl, Shift or Alt; use Ctrl+C, Ctrl+V and Ctrl+X to copy, paste and cut
- Removed right-to-left text direction, so the editor is always left-to-right and Ctrl+L does nothing
- Exit app when closing last tab is now on by default, so closing the last tab with Ctrl+W closes Notepads
- Ctrl+R now reloads the open file from disk
- Removed the 1 MB file size limit, so larger files can be opened
- Line and column tracking in the status bar is faster in large files
- The status bar now shows how many words the file has, and how many of them are selected
- The section list in Settings now always stays open with its titles showing, and its collapse button is gone
- The Settings panel is wider so the open section list and its content fit side by side
- The Session Snapshot Settings description in Settings is now shorter and easier to read
- Notepads now lists .bat and .cmd among the file types it supports
- Added Change case to the right-click menu, with UPPERCASE, lowercase, Title Case, Sentence case and tOGGLE cASE for selected text
- Change case is hidden from the right-click menu when no text is selected
- Change case turns i into İ and I into ı while a Turkish keyboard is active
- Markdown files (.md, .markdown, .mkd, .mdwn, .mdown, .markdn, .mdtxt) now open in a full-window preview instead of the editor
- Alt+P or Toggle Preview in the right-click menu switches a Markdown file between the full-window preview and the editor
- Esc closes the Markdown preview and returns to the editor
- Removed the side-by-side split between a Markdown file and its preview
- Markdown files restored from the last session or dragged in from another window also open in the full-window preview
- The Markdown preview has roomier margins for full-window reading
- Markdown code blocks now recognize common language names such as cpp, py, cs, js, ts, sh, bash, yml and md for highlighting
- Markdown code blocks also accept language names written with a language- prefix
- Code in the Markdown preview now has colors and thin borders that suit the light, dark and high contrast themes
- The save reminder shown when closing Notepads no longer uses a fixed blue button color
- Added Korean (Johab) to the encoding list
- On Korean Windows, Auto Guess Encoding falls back to Korean (Johab) when it cannot tell the encoding
- Updated DiffPlex from 1.7.2 to 1.9.0
- Updated Microsoft.Xaml.Behaviors.Uwp.Managed from 2.0.1 to 3.0.1
- Updated Newtonsoft.Json from 13.0.3 to 13.0.4
- Updated System.Text.Json from 9.0.2 to 11.0.1
- Updated UTF.Unknown from 2.5.1 to 2.8.0
- Updated Win2D.uwp from 1.28.2 to 1.28.3
- Fixed the Markdown preview staying empty for files that start with two horizontal rules (---)
- Fixed the Markdown preview crashing on some tables
- Fixed the YAML header in the Markdown preview taking its border color from tables
- Fixed the Redo item in the right-click menu showing a wrong shortcut instead of Ctrl+Shift+Z
- Fixed session snapshot getting stuck for good when it was switched off while a snapshot was being saved
- Fixed the file path menu in the status bar opening at the file status icon instead of at the path
- Fixed Find, Replace and Go To opening hidden boxes while a Markdown file shows the full-window preview
- Fixed Notepads sometimes no longer noticing when an open file was changed outside Notepads
