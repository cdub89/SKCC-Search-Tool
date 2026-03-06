# SKCC Search Tool – Integration with SKCC Logger (Go)

## Button placement

In the SKCC Logger main window, add a **"Search Members"** button:

- **Position**: Between the **"Monthly Brag"** button and the **magnifying glass (search)** icon on the right.
- **Row**: Same control row as "Start Logging", "Save Log", "Edit Row(s)", "Delete Row(s)", "Generate Award Applications", "Monthly Brag".

## Behavior

- **Click**: Open the Search Tool UI in the embedded browser (Chrome/Edge `--app` mode) at `https://localhost:<port>`, where `<port>` is the dynamically assigned port of the embedded HTTP server that serves the search tool.
- The search tool is served by the same Go binary (embedded HTML/CSS/JS + API for search, refresh, status).

## UI reference (from Logger screenshot)

- Window title: e.g. `SKCCLogger v2 - WX7V-SKCC-Master-Log-2026.adi`
- Button row (left to right): Start Logging | Save Log | Edit Row(s) | Delete Row(s) | Generate Award Applications | **Monthly Brag** | **[Search Members]** | 🔍 (search) | ⚙ (settings)

## Implementation notes (for Logger repo)

1. **Add button** in the same container as "Monthly Brag", after "Monthly Brag" and before the search icon.
2. **Label**: `Search Members`.
3. **On click**: get the search server base URL (e.g. from app config or the embedded server’s chosen port), then open that URL in the existing `--app` browser window (or new window/tab as per Logger’s design).
4. Ensure the embedded search server is started with the rest of the app (or on first use of "Search Members") and that the port is known to the UI layer so it can build the URL.

---

*This repo contains the Avalonia Search Tool; the Go port and Logger integration live in the SKCC Logger project.*
