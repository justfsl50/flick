import Foundation
import CoreGraphics
import AppKit

// Match only known bundle identifiers. Never infer shortcuts from window text.
enum Target {
    case browser, finder, editor, terminal

    init?(_ id: String) {
        switch id.lowercased() {
        case "com.apple.safari", "com.google.chrome", "com.brave.browser",
             "org.mozilla.firefox", "com.microsoft.edgemac": self = .browser
        case "com.apple.finder": self = .finder
        case "com.apple.terminal": self = .terminal
        case "com.microsoft.vscode", "com.todesktop.230313mzl4w4u92", "com.vscodium": self = .editor
        default: return nil
        }
    }
}

enum ResultAction: Equatable {
    case click, cancel, newTab, newFile, close, back, forward
}

struct Stroke {
    let app: Target
    let origin: CGPoint
    var moved = false
    var scrolled = false
    var cancelled = false

    mutating func track(_ point: CGPoint) {
        if max(abs(point.x - origin.x), abs(point.y - origin.y)) > 8 { moved = true }
    }

    mutating func release(_ point: CGPoint) -> ResultAction {
        track(point)
        if cancelled || scrolled { return .cancel }
        if !moved { return .click }
        let x = point.x - origin.x, y = point.y - origin.y
        // Unclear diagonals and returning to center are intentional no-ops.
        if abs(y) >= 56 && abs(y) >= 1.7 * abs(x) {
            if y < 0 { return app == .editor ? .newFile : .newTab }
            return app == .terminal ? .cancel : .close
        }
        if abs(x) >= 56 && abs(x) >= 1.7 * abs(y) && (app == .browser || app == .finder) {
            return x < 0 ? .back : .forward
        }
        return .cancel
    }
}

func checkGestures() {
    precondition(Target("com.apple.Safari") == .browser)
    precondition(Target("unknown") == nil)
    var s = Stroke(app: .browser, origin: .zero)
    precondition(s.release(CGPoint(x: 2, y: 3)) == .click)
    precondition(s.release(CGPoint(x: 40, y: 0)) == .cancel)
    precondition(s.release(CGPoint(x: 65, y: 65)) == .cancel)
    precondition(s.release(.zero) == .cancel)
    precondition(s.release(CGPoint(x: -80, y: 0)) == .back)
    precondition(s.release(CGPoint(x: 80, y: 0)) == .forward)
    precondition(s.release(CGPoint(x: 0, y: -80)) == .newTab)
    precondition(s.release(CGPoint(x: 0, y: 80)) == .close)
    s.scrolled = true
    precondition(s.release(CGPoint(x: 0, y: 80)) == .cancel)
    s = Stroke(app: .editor, origin: .zero)
    precondition(s.release(CGPoint(x: 0, y: -80)) == .newFile)
    s.cancelled = true
    precondition(s.release(CGPoint(x: 0, y: 80)) == .cancel)
    s = Stroke(app: .terminal, origin: .zero)
    precondition(s.release(CGPoint(x: 0, y: 80)) == .cancel)
    print("Mac gesture checks passed")
}

if CommandLine.arguments.contains("--self-test") {
    checkGestures()
    exit(0)
}

let tabs = CommandLine.arguments.contains("--tabs")
let mouse = CommandLine.arguments.contains("--mouse")
var last: UInt64 = 0

// Only use the front application's visible, normal-level window under the pointer.
// Query geometry and owner IDs once on press. Background windows get native input.
func ownsPoint(_ point: CGPoint, pid: pid_t) -> Bool {
    guard let windows = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]] else { return false }
    for info in windows {
        guard let rect = info[kCGWindowBounds as String] as? [String: Any],
              let bounds = CGRect(dictionaryRepresentation: rect as CFDictionary),
              bounds.contains(point) else { continue }
        return info[kCGWindowLayer as String] as? Int == 0 && info[kCGWindowOwnerPID as String] as? Int32 == pid
    }
    return false
}

struct Capture {
    let pid: pid_t
    let down: CGEvent
    var stroke: Stroke
}
var held: Capture?

func send(_ code: CGKeyCode, _ flags: CGEventFlags) {
    guard let down = CGEvent(keyboardEventSource: nil, virtualKey: code, keyDown: true),
          let up = CGEvent(keyboardEventSource: nil, virtualKey: code, keyDown: false) else { return }
    down.flags = flags
    up.flags = flags
    down.post(tap: .cghidEventTap)
    up.post(tap: .cghidEventTap)
}

func handle(_ proxy: CGEventTapProxy, _ kind: CGEventType, _ event: CGEvent,
            _ ctx: UnsafeMutableRawPointer?) -> Unmanaged<CGEvent>? {
    let pass = Unmanaged.passUnretained(event)
    if kind == .tapDisabledByTimeout || kind == .tapDisabledByUserInput {
        held = nil
        CFRunLoopStop(CFRunLoopGetCurrent())
        return pass
    }
    let mods = event.flags.intersection([.maskControl, .maskCommand, .maskAlternate, .maskShift])
    if kind == .rightMouseDown {
        held = nil
        guard mods.isEmpty,
              let app = NSWorkspace.shared.frontmostApplication,
              let target = Target(app.bundleIdentifier ?? ""),
              ownsPoint(event.location, pid: app.processIdentifier),
              let copy = event.copy() else { return pass }
        held = Capture(pid: app.processIdentifier, down: copy,
                       stroke: Stroke(app: target, origin: event.location))
        last = 0
        return nil
    }
    if var capture = held {
        if !mods.isEmpty || NSWorkspace.shared.frontmostApplication?.processIdentifier != capture.pid ||
           kind == .leftMouseDown || kind == .otherMouseDown {
            capture.stroke.cancelled = true
        }
        if kind == .rightMouseUp {
            held = nil
            switch capture.stroke.release(event.location) {
            case .click:
                // Reinsert the delayed press downstream immediately before the real release.
                capture.down.tapPostEvent(tap: proxy)
                return pass
            case .newTab: send(17, .maskCommand)
            case .newFile: send(45, .maskCommand)
            case .close: send(13, .maskCommand)
            case .back: send(33, .maskCommand)
            case .forward: send(30, .maskCommand)
            case .cancel: break
            }
            return nil
        }
        if kind == .rightMouseDragged { capture.stroke.track(event.location) }
        if kind == .scrollWheel { capture.stroke.scrolled = true }
        held = capture
        if kind == .rightMouseDragged { return nil }
        if kind != .scrollWheel { return pass }
        if capture.stroke.cancelled || capture.stroke.moved { return nil }
    }
    guard kind == .scrollWheel else { return pass }
    let keys: CGEventFlags = held == nil ? mods : .maskControl
    guard keys == .maskCommand || (tabs && keys == .maskControl) || held != nil else { return pass }
    if held == nil && keys == .maskControl &&
        Target(NSWorkspace.shared.frontmostApplication?.bundleIdentifier ?? "") == nil { return pass }
    let delta = event.getIntegerValueField(.scrollWheelEventDeltaAxis1)
    if delta == 0 { return held == nil ? pass : nil }
    if event.getIntegerValueField(.scrollWheelEventMomentumPhase) != 0 { return nil }
    if event.timestamp &- last < 110_000_000 { return nil }
    last = event.timestamp
    send(48, delta > 0 ? keys.union(.maskShift) : keys)
    return nil
}

var events: [CGEventType] = [.scrollWheel]
if mouse {
    events += [.rightMouseDown, .rightMouseDragged, .rightMouseUp, .leftMouseDown, .otherMouseDown]
}
let mask = events.reduce(CGEventMask(0)) { $0 | (CGEventMask(1) << $1.rawValue) }
guard let tap = CGEvent.tapCreate(tap: .cgSessionEventTap, place: .headInsertEventTap,
        options: .defaultTap, eventsOfInterest: mask, callback: handle, userInfo: nil),
      let source = CFMachPortCreateRunLoopSource(nil, tap, 0) else {
    print("Cannot receive gestures. Check Accessibility permissions.")
    exit(1)
}
CFRunLoopAddSource(CFRunLoopGetCurrent(), source, .commonModes)
CGEvent.tapEnable(tap: tap, enable: true)
print("Command + wheel switches apps. Press Ctrl+C to quit.")
if mouse { print("Right + wheel cycles tabs. Return a drag to its start to cancel.") }
CFRunLoopRun()
CGEvent.tapEnable(tap: tap, enable: false)
