// Standalone SKCC Search Tool with embedded HTTP UI.
// Run: go run .  (opens browser to search window)
package main

import (
	"embed"
	"encoding/json"
	"fmt"
	"io"
	"io/fs"
	"log"
	"net"
	"net/http"
	"os"
	"os/exec"
	"path/filepath"
	"runtime"
	"strings"
	"sync"
	"time"
)

//go:embed static/search/*
var searchFS embed.FS

type Member struct {
	SkccNumber        string `json:"skccNumber"`
	CallSign          string `json:"callSign"`
	Name              string `json:"name"`
	City              string `json:"city"`
	State             string `json:"state"`
	PreviousCallSigns string `json:"previousCallSigns"`
	MembershipDate    string `json:"membershipDate"`
}

var (
	members     []Member
	membersMu   sync.RWMutex
	lastModTime time.Time
)

const (
	dataURL      = "https://skccgroup.com/search/skcclist.txt"
	dataFileName = "skcclist.txt"
	maxResults   = 500
)

func dataFilePath() (string, error) {
	cfg, err := os.UserConfigDir()
	if err != nil {
		return "", err
	}
	dataDir := filepath.Join(cfg, "SKCC-Search-Tool", "Data")
	return filepath.Join(dataDir, dataFileName), nil
}

func sanitizeField(input string, maxLen int) string {
	trimmed := strings.TrimSpace(input)
	if len(trimmed) > maxLen {
		trimmed = trimmed[:maxLen]
	}
	// Remove control characters except CR/LF.
	return strings.Map(func(r rune) rune {
		if (r < 32 && r != '\r' && r != '\n') || r == 127 {
			return -1
		}
		return r
	}, trimmed)
}

func parseMemberLine(line string) (Member, bool) {
	parts := strings.Split(line, "|")
	if len(parts) < 7 {
		return Member{}, false
	}
	return Member{
		SkccNumber:        sanitizeField(parts[0], 20),
		CallSign:          sanitizeField(parts[1], 50),
		Name:              sanitizeField(parts[2], 100),
		City:              sanitizeField(parts[3], 100),
		State:             sanitizeField(parts[4], 50),
		PreviousCallSigns: sanitizeField(parts[5], 500),
		MembershipDate:    sanitizeField(parts[6], 20),
	}, true
}

func loadMembersFromFile(path string) ([]Member, time.Time, error) {
	content, err := os.ReadFile(path)
	if err != nil {
		return nil, time.Time{}, err
	}
	info, err := os.Stat(path)
	if err != nil {
		return nil, time.Time{}, err
	}
	lines := strings.Split(strings.ReplaceAll(string(content), "\r\n", "\n"), "\n")
	if len(lines) < 2 {
		return nil, time.Time{}, fmt.Errorf("member file has insufficient data")
	}

	out := make([]Member, 0, len(lines)-1)
	for _, line := range lines[1:] { // skip header
		if strings.TrimSpace(line) == "" {
			continue
		}
		member, ok := parseMemberLine(line)
		if ok {
			out = append(out, member)
		}
	}
	return out, info.ModTime(), nil
}

func updateDataFile(path string) error {
	req, err := http.NewRequest(http.MethodGet, dataURL, nil)
	if err != nil {
		return err
	}
	req.Header.Set("User-Agent", "SKCC-Go-Search/1.0")

	client := &http.Client{Timeout: 2 * time.Minute}
	resp, err := client.Do(req)
	if err != nil {
		return err
	}
	defer resp.Body.Close()

	if resp.StatusCode < 200 || resp.StatusCode >= 300 {
		return fmt.Errorf("download failed: %s", resp.Status)
	}

	body, err := io.ReadAll(resp.Body)
	if err != nil {
		return err
	}
	if len(strings.TrimSpace(string(body))) == 0 {
		return fmt.Errorf("downloaded file is empty")
	}
	lines := strings.Split(strings.ReplaceAll(string(body), "\r\n", "\n"), "\n")
	if len(lines) < 2 || !strings.Contains(lines[0], "|") {
		return fmt.Errorf("downloaded file has invalid format")
	}

	if err := os.MkdirAll(filepath.Dir(path), 0o755); err != nil {
		return err
	}
	tmpPath := path + ".tmp"
	if err := os.WriteFile(tmpPath, body, 0o644); err != nil {
		return err
	}
	return os.Rename(tmpPath, path)
}

func loadMembersAtStartup() error {
	path, err := dataFilePath()
	if err != nil {
		return err
	}

	// Always try to download fresh data on startup.
	if err := updateDataFile(path); err != nil {
		log.Printf("Download failed (%v). Falling back to cached file if available.", err)
	}

	loaded, mod, err := loadMembersFromFile(path)
	if err != nil {
		return fmt.Errorf("unable to load member data from cache at %s: %w", path, err)
	}

	membersMu.Lock()
	members = loaded
	lastModTime = mod
	membersMu.Unlock()
	log.Printf("Loaded %d members from %s", len(loaded), path)
	return nil
}

func containsIgnoreCase(s, sub string) bool {
	return strings.Contains(strings.ToLower(s), strings.ToLower(sub))
}

func memberMatchesAllWords(m Member, words []string) bool {
	for _, word := range words {
		ok := containsIgnoreCase(m.CallSign, word) ||
			containsIgnoreCase(m.Name, word) ||
			containsIgnoreCase(m.SkccNumber, word) ||
			containsIgnoreCase(m.City, word) ||
			containsIgnoreCase(m.State, word) ||
			containsIgnoreCase(m.PreviousCallSigns, word)
		if !ok {
			return false
		}
	}
	return true
}

func searchMembers(list []Member, q string, max int) []Member {
	q = strings.TrimSpace(q)
	if q == "" {
		if max > len(list) {
			max = len(list)
		}
		return list[:max]
	}
	words := strings.Fields(q)
	var out []Member
	for i := range list {
		if memberMatchesAllWords(list[i], words) {
			out = append(out, list[i])
			if len(out) >= max {
				break
			}
		}
	}
	return out
}

func main() {
	// Always attempt web download at startup, with fallback to previous cached copy.
	if err := loadMembersAtStartup(); err != nil {
		log.Printf("Member data load failed at startup: %v", err)
	}

	// Serve search tool at root
	searchRoot, _ := fs.Sub(searchFS, "static/search")
	http.Handle("/", http.FileServer(http.FS(searchRoot)))

	// API for search tool
	http.HandleFunc("/api/members", func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Content-Type", "application/json")
		membersMu.RLock()
		list := members
		membersMu.RUnlock()
		q := r.URL.Query().Get("q")
		results := searchMembers(list, q, maxResults)
		_ = json.NewEncoder(w).Encode(results)
	})

	http.HandleFunc("/api/status", func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Content-Type", "application/json")
		membersMu.RLock()
		n := len(members)
		mod := lastModTime
		membersMu.RUnlock()
		var lastUpdate string
		if !mod.IsZero() {
			lastUpdate = mod.Format(time.RFC3339)
		}
		_ = json.NewEncoder(w).Encode(map[string]interface{}{
			"totalMembers": n,
			"lastUpdate":   lastUpdate,
		})
	})

	// Listen on dynamic port
	listener, err := listenOnRandomPort()
	if err != nil {
		log.Fatal(err)
	}
	port := listener.Addr().(*net.TCPAddr).Port
	baseURL := fmt.Sprintf("http://localhost:%d", port)

	log.Printf("SKCC Search Tool at %s", baseURL)

	go func() {
		if err := http.Serve(listener, nil); err != nil {
			log.Fatal(err)
		}
	}()

	openBrowser(baseURL)
	select {} // keep running
}

func listenOnRandomPort() (net.Listener, error) {
	return net.Listen("tcp", "127.0.0.1:0")
}

func openBrowser(url string) {
	switch runtime.GOOS {
	case "windows":
		if err := exec.Command("cmd", "/c", "start", "", url).Start(); err != nil {
			log.Printf("Could not open browser: %v", err)
		}
		return
	case "darwin":
		if err := exec.Command("open", url).Start(); err != nil {
			log.Printf("Could not open browser: %v", err)
		}
		return
	default:
		if err := exec.Command("xdg-open", url).Start(); err != nil {
			log.Printf("Could not open browser: %v", err)
		}
		return
	}
}
