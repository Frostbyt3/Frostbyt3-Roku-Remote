# Frostbyt3 Roku Remote — Development Roadmap

## Completed

- [x] Create native WPF project targeting .NET 10 LTS.
- [x] Implement Roku device model and SSDP discovery across IPv4 interfaces.
- [x] Add multiple discovery attempts and endpoint deduplication.
- [x] Implement device information queries and identity verification.
- [x] Implement ECP keypress, key-down, and key-up service methods.
- [x] Implement JSON settings loading and saving.
- [x] Implement lightweight MVVM infrastructure and view navigation.
- [x] Build device selection screen, refresh, cancellation, and manual IP controls.
- [x] Implement last-device persistence and automatic reconnection preference.
- [x] Build dark theme and reusable control templates.
- [x] Build physical Roku-style remote interface with cross-shaped directional pad.
- [x] Test standard remote buttons on Roku Premiere.

## Next session — Press and hold

- [ ] Test `/keydown` and `/keyup` directly on the Roku before wiring up the UI.
- [ ] Add key-down and key-up operations to `RemoteViewModel.cs`.
- [ ] Create `Source/Behaviors/RemoteHoldBehavior.cs` as a reusable WPF attached behavior.
- [ ] Enable hold behavior for rewind, fast forward, directional buttons, and volume up/down where supported.
- [ ] Prevent duplicate keypress commands when using hold behavior.
- [ ] Preserve normal short-click behavior.
- [ ] Release held keys on mouse-up, lost capture, window deactivation, navigation, and shutdown.
- [ ] Serialize down/up requests so a release cannot overtake its corresponding press; handle failures and cancellation safely.
- [ ] Test rapid clicks, long holds, dragging outside a button, and interrupted connections.

## Keyboard and text input

- [ ] Add keyboard shortcuts: arrow keys, Enter for OK, Escape for Back, and playback shortcuts.
- [x] Add a keyboard icon and dedicated text input mode.
- [x] Implement literal character input using ECP `Lit_` keypresses.
- [x] Send characters sequentially with appropriate URL encoding; support spaces, punctuation, and pasted text.
- [x] Implement a Roku Backspace control.
- [ ] Test special characters and Unicode compatibility on physical Roku devices.
- [ ] Prevent navigation shortcuts from interfering with text entry.
- [ ] Test search and text input in multiple Roku applications; document app-specific limitations.

## Settings and window polish

- [ ] Implement dedicated settings view and navigation.
- [ ] Expose automatic reconnection preference in settings.
- [ ] Add always-on-top option.
- [ ] Replace native title bar with dark window chrome while preserving resizing, dragging, and window controls.
- [ ] Create application icon and consolidate reusable vector icons in `Resources/Icons/Icons.xaml`.
- [ ] Refine progress indicator, muted text contrast, and primary button foreground.
- [ ] Test minimum window size, scrolling, DPI scaling, keyboard focus, and accessibility.

## Streaming applications

- [ ] Implement installed-app discovery and application launching through ECP, subject to Roku software restrictions.
- [ ] Add configurable shortcut buttons styled like physical remote app buttons.
- [ ] Persist shortcut preferences and handle missing or uninstalled applications.

## Reliability and compatibility

- [ ] Verify manual IP connection, refresh, cancellation, and empty-state behavior.
- [ ] Test automatic reconnection with changed IP addresses, unavailable devices, and cancellation.
- [ ] Test discovery with multiple Roku devices and network interfaces.
- [ ] Verify power, sleep, and volume commands on supported Roku models; refine capability detection.
- [ ] Improve connection status and command failure feedback.
- [ ] Consider atomic settings writes and recovery from invalid JSON.
- [ ] Review network response validation and ensure requests remain local.

## Distribution

- [ ] Decide on application versioning and distribution license.
- [ ] Configure release publishing and choose framework-dependent or self-contained deployment.
- [ ] Consider an installer and optional system tray functionality.
- [ ] Add screenshots and usage documentation after UI polish.

## Current known limitation

The standard remote is functional on the tested Roku Premiere, but rewind and fast-forward cannot currently be held down through the interface. Native ECP hold behavior is the immediate priority, followed by keyboard and text input support.
