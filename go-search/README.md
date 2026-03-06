# SKCC Go Search (Standalone)

Standalone Go version of the SKCC Search Tool. It runs an embedded HTTP server and opens the search UI in your default browser.

## What it does

- **Search Tool**: Embedded search UI (HTML/CSS/JS) that uses SKCC web member data, matching the Avalonia app approach.
- **Member data source**: `https://skccgroup.com/search/skcclist.txt`
- **Caching**: Data is cached locally at:
  - **Windows**: `%APPDATA%\SKCC-Search-Tool\Data\skcclist.txt`
  - **Linux/macOS**: `~/.config/SKCC-Search-Tool/Data/skcclist.txt`
- **Startup behavior**: On every app start, the app attempts to download fresh member data. If the download site is unavailable, it falls back to the existing cached file from the previous successful download.

## Run the demo

```bash
cd go-search
go run .
```

- Your browser opens to `http://localhost:<port>`.
- Type in the search box (e.g. `WA`, `Seattle`, `WX7V`) to filter.

## Build a standalone executable

```bash
go build -o go-search.exe .
./go-search.exe
```
