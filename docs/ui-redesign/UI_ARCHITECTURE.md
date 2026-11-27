# UI architecture

The target layout uses two responsive columns at 880×680 DIP by default, 640×580 minimum, and 960×720 expanded. Collapse to a single scrollable column below 760 DIP. All dimensions are device-independent; test 100–200% Windows DPI with monitor changes, text scaling, focus and clipping. Use per-monitor DPI transforms when mapping persisted placement to physical monitor work areas.

The redesign is presentation-only: preserve existing display-mode validation, rollback watchdog, hotkeys, tray, settings, localization, diagnostics and update behavior. UI components expose state and events; the existing application owns side effects. Confirmation must never replace the display-mode watchdog.
