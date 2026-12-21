---
name: wpf-code-optimization
description: Audits and refactors C# / .NET 10 WPF code in IskolarsSaanTayo for UI responsiveness, JSON I/O efficiency, BitmapImage memory hygiene, list virtualization, and WebView2 lifecycle. Use when optimizing performance or fixing UI stutter.
---

# WPF Code Optimization

Audit and optimize performance bottlenecks in `IskolarsSaanTayo` without changing intended behavior. Read `AGENTS.md` for build/run commands and stay within the active spec's **Allowed File Scope** in `docs/specs/`.

## Focus Areas

1. **UI Thread & File I/O:**
   - Avoid repeated synchronous `File.ReadAllText` / `JsonSerializer.Deserialize` calls inside loops, item-card constructors, or property getters. Load once per view/service refresh and pass data down.
   - Keep heavy I/O or image decoding off the UI thread (`Task.Run`) and marshal only final UI updates back via `Dispatcher`.
2. **Algorithmic Lookups:**
   - Replace nested `foreach` / repeated `.FirstOrDefault(...)` LINQ scans over places, users, or ratings with `Dictionary<string, T>` or `HashSet<string>` (`O(1)` lookup).
3. **Image & Memory Hygiene (`PlaceImageUtil` & Place Cards):**
   - Load `BitmapImage` with `BitmapCacheOption.OnLoad` so file handles are released immediately.
   - Set `DecodePixelWidth` to match display thumbnail bounds instead of decoding full-resolution images into memory, and call `.Freeze()` when created on a background thread.
4. **WPF Layout & Virtualization:**
   - Use `VirtualizingStackPanel` (`VirtualizingPanel.IsVirtualizing="True"`) for long scrollable lists instead of non-virtualized `ItemsControl` + `StackPanel` inside `ScrollViewer` when item counts grow.
5. **WebView2 & Event Subscriptions (`MapView` & `PlaceDataNotifier`):**
   - Avoid re-initializing `WebView2` on tab/view switches when state can be updated via script/message passing, and dispose/unsubscribe event handlers (`PlaceDataNotifier`) on `Unloaded`.

## Verification

- Run the build command (and `dotnet test` if present) from `AGENTS.md` and confirm 0 errors and 0 warnings.
