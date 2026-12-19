import AppKit
import ApplicationServices
import Carbon
import CoreGraphics
import Foundation

enum Intent: Hashable {
    case create, closeTab, back, forward, find, previousTab, nextTab
}

enum ResultAction: Equatable {
    case click, cancel, invoke(Intent)
}

struct Stroke {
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
        let dx = point.x - origin.x
        let dy = point.y - origin.y
        if abs(dy) >= 56 && abs(dy) >= 1.7 * abs(dx) {
            return .invoke(dy < 0 ? .create : .closeTab)
        }
        if abs(dx) >= 56 && abs(dx) >= 1.7 * abs(dy) {
            return .invoke(dx < 0 ? .back : .forward)
        }
        if dx < -38 && dy > 38 && abs(dx) < 1.7 * dy && dy < 1.7 * abs(dx) {
            return .invoke(.find)
        }
        return .cancel
    }
}

// Match complete labels. Close Window, Close All and similar actions stay unbound.
func menuIntent(_ title: String) -> (Intent, Int)? {
    let name = title.trimmingCharacters(in: .whitespacesAndNewlines)
        .trimmingCharacters(in: CharacterSet(charactersIn: ".…"))
        .trimmingCharacters(in: .whitespaces)
        .lowercased()
    switch name {
    case "new tab": return (.create, 4)
    case "new file", "new text file", "new document", "new note": return (.create, 3)
    case "new": return (.create, 2)
    case "new window": return (.create, 1)
    case "close tab", "close current tab": return (.closeTab, 1)
    case "back", "go back": return (.back, 1)
    case "forward", "go forward": return (.forward, 1)
    case "find", "find in page", "find on page": return (.find, 1)
    case "previous tab", "show previous tab", "select previous tab": return (.previousTab, 1)
    case "next tab", "show next tab", "select next tab": return (.nextTab, 1)
    default: return nil
    }
}

func checkGestures() {
    func decision(_ x: CGFloat, _ y: CGFloat) -> ResultAction {
        var stroke = Stroke(origin: .zero)
        return stroke.release(CGPoint(x: x, y: y))
    }
    precondition(decision(2, 3) == .click)
    precondition(decision(0, -40) == .cancel)
    precondition(decision(0, -80) == .invoke(.create))
    precondition(decision(0, 80) == .invoke(.closeTab))
    precondition(decision(-80, 0) == .invoke(.back))
    precondition(decision(80, 0) == .invoke(.forward))
    precondition(decision(-65, 65) == .invoke(.find))
    precondition(decision(65, 65) == .cancel)
    var stroke = Stroke(origin: .zero)
    stroke.track(CGPoint(x: 65, y: 65))
    precondition(stroke.release(.zero) == .cancel)
    stroke.scrolled = true
    precondition(stroke.release(CGPoint(x: 0, y: 80)) == .cancel)
    precondition(menuIntent("Find…")?.0 == .find)
    precondition(menuIntent("Close Tab")?.0 == .closeTab)
    precondition(menuIntent("Close") == nil)
    precondition(menuIntent("Close Window") == nil)
    precondition(menuIntent("Close All Tabs") == nil)
    precondition(menuIntent("Find Next") == nil)
    precondition(menuIntent("Go Forward")?.0 == .forward)
    precondition(menuIntent("Select Previous Tab")?.0 == .previousTab)
    precondition(menuIntent("New Tab")!.1 > menuIntent("New Window")!.1)
    precondition(menuIntent("Find…")?.0 == .find)
    precondition(preset(.nextTab, id: "com.google.antigravity") == Shortcut(kVK_DownArrow, .maskAlternate))
    precondition(preset(.closeTab, id: "com.anthropic.claudefordesktop") == nil)
    precondition(preset(.create, id: "com.apple.notes") == Shortcut(kVK_ANSI_N, .maskCommand))
    precondition(preset(.previousTab, id: "org.mozilla.firefox") ==
                 Shortcut(kVK_LeftArrow, [.maskCommand, .maskAlternate]))
    precondition(preset(.nextTab, id: "com.google.chrome") ==
                 Shortcut(kVK_RightArrow, [.maskCommand, .maskAlternate]))
    precondition(preset(.forward, id: "com.microsoft.vscode") ==
                 Shortcut(kVK_ANSI_Minus, [.maskControl, .maskShift]))
    precondition(preset(.closeTab, id: "com.apple.safari") == nil)
    precondition(preset(.previousTab, id: "com.example.unknown") == nil)
    print("Mac gesture, menu-selection and shortcut checks passed")
}

if CommandLine.arguments.contains("--self-test") {
    checkGestures()
    exit(0)
}

let mouse = CommandLine.arguments.contains("--mouse")
let tabs = CommandLine.arguments.contains("--tabs")
let workspace = NSWorkspace.shared

// Accessibility calls can wait for the target application. Keep them off the tap.
let discovery = DispatchQueue(label: "org.flick.menu-discovery", qos: .userInitiated)
let actions = DispatchQueue(label: "org.flick.menu-actions", qos: .userInteractive)
let system = AXUIElementCreateSystemWide()
AXUIElementSetMessagingTimeout(system, 0.04)

func attribute(_ element: AXUIElement, _ name: String) -> CFTypeRef? {
    var value: CFTypeRef?
    return AXUIElementCopyAttributeValue(element, name as CFString, &value) == .success ? value : nil
}

func element(_ parent: AXUIElement, _ name: String) -> AXUIElement? {
    guard let value = attribute(parent, name), CFGetTypeID(value) == AXUIElementGetTypeID()
    else { return nil }
    return unsafeDowncast(value, to: AXUIElement.self)
}

func children(_ parent: AXUIElement, limit: Int) -> [AXUIElement] {
    var values: CFArray?
    guard AXUIElementCopyAttributeValues(parent, kAXChildrenAttribute as CFString, 0, limit, &values) == .success
    else { return [] }
    return values as? [AXUIElement] ?? []
}

func secureFocus() -> Bool {
    guard let focus = element(system, kAXFocusedUIElementAttribute) else { return false }
    let secure = "AXSecureTextField"
    return attribute(focus, kAXRoleAttribute) as? String == secure ||
           attribute(focus, kAXSubroleAttribute) as? String == secure
}

func eligibleApplication(_ app: NSRunningApplication) -> Bool {
    guard app.activationPolicy == .regular, let id = app.bundleIdentifier?.lowercased()
    else { return false }
    let blocked = ["1password", "bitwarden", "keepass", "password", "keychain",
                   "securityagent", "loginwindow", "screensaver", "authhost"]
    return !blocked.contains { id.contains($0) }
}

struct MenuAction {
    let title: String
    let rank: Int
    let item: AXUIElement
}

struct MenuSnapshot {
    let pid: pid_t
    let bounds: CGRect
    let window: AXUIElement
    let choices: [Intent: MenuAction]
}

func windowBounds(_ window: AXUIElement) -> CGRect? {
    guard let position = attribute(window, kAXPositionAttribute),
          let size = attribute(window, kAXSizeAttribute),
          CFGetTypeID(position) == AXValueGetTypeID(), CFGetTypeID(size) == AXValueGetTypeID()
    else { return nil }
    var origin = CGPoint.zero
    var extent = CGSize.zero
    guard AXValueGetValue(unsafeDowncast(position, to: AXValue.self), .cgPoint, &origin),
          AXValueGetValue(unsafeDowncast(size, to: AXValue.self), .cgSize, &extent)
    else { return nil }
    return CGRect(origin: origin, size: extent)
}

func scanMenus(_ pid: pid_t) -> MenuSnapshot? {
    let app = AXUIElementCreateApplication(pid)
    AXUIElementSetMessagingTimeout(app, 0.04)
    guard let window = element(app, kAXFocusedWindowAttribute),
          attribute(window, kAXSubroleAttribute) as? String == kAXStandardWindowSubrole,
          let bounds = windowBounds(window), !secureFocus()
    else { return nil }
    guard let bar = element(app, kAXMenuBarAttribute)
    else { return MenuSnapshot(pid: pid, bounds: bounds, window: window, choices: [:]) }
    let deadline = ProcessInfo.processInfo.systemUptime + 0.36
    var remaining = 360
    var results: [Intent: MenuAction] = [:]
    func visit(_ item: AXUIElement, depth: Int) {
        guard remaining > 0, ProcessInfo.processInfo.systemUptime < deadline else { return }
        remaining -= 1
        let role = attribute(item, kAXRoleAttribute) as? String
        if role == kAXMenuItemRole,
           let title = attribute(item, kAXTitleAttribute) as? String,
           let (intent, rank) = menuIntent(title), (results[intent]?.rank ?? 0) < rank,
           children(item, limit: 1).isEmpty {
            var supported: CFArray?
            if AXUIElementCopyActionNames(item, &supported) == .success,
               (supported as? [String])?.contains(kAXPressAction) == true {
                results[intent] = MenuAction(title: title, rank: rank, item: item)
            }
        }
        guard depth > 0, ProcessInfo.processInfo.systemUptime < deadline else { return }
        if role == kAXMenuRole || role == kAXMenuBarItemRole || role == kAXMenuItemRole {
            for child in children(item, limit: 70) { visit(child, depth: depth - 1) }
        }
    }
    // Discard the system menu, then traverse the app's native menu bar.
    for (index, menu) in children(bar, limit: 28).enumerated() where index != 0 {
        visit(menu, depth: 5)
    }
    return MenuSnapshot(pid: pid, bounds: bounds, window: window, choices: results)
}

struct Shortcut: Equatable {
    let virtualKey: CGKeyCode
    let flags: CGEventFlags

    init(_ key: Int, _ flags: CGEventFlags = .maskCommand) {
        self.virtualKey = CGKeyCode(key)
        self.flags = flags
    }
}

func preset(_ intent: Intent, id: String) -> Shortcut? {
    switch (id, intent) {
    case ("com.google.antigravity", .create), ("com.openai.chat", .create),
         ("com.openai.codex", .create), ("com.anthropic.claudefordesktop", .create):
        return Shortcut(kVK_ANSI_N)
    case ("com.google.antigravity", .previousTab): return Shortcut(kVK_UpArrow, .maskAlternate)
    case ("com.google.antigravity", .nextTab): return Shortcut(kVK_DownArrow, .maskAlternate)
    case ("com.google.antigravity", .find), ("com.anthropic.claudefordesktop", .find):
        return Shortcut(kVK_ANSI_K)
    case ("com.openai.chat", .find), ("com.openai.codex", .find):
        return Shortcut(kVK_ANSI_F)
    case ("com.openai.chat", .previousTab), ("com.openai.codex", .previousTab):
        return Shortcut(kVK_Tab, [.maskControl, .maskShift])
    case ("com.openai.chat", .nextTab), ("com.openai.codex", .nextTab):
        return Shortcut(kVK_Tab, .maskControl)
    case ("com.apple.notes", .create), ("com.apple.textedit", .create),
         ("com.microsoft.vscode", .create), ("com.todesktop.230313mzl4w4u92", .create),
         ("com.vscodium", .create):
        return Shortcut(kVK_ANSI_N)
    case ("com.apple.safari", .create), ("com.google.chrome", .create),
         ("com.brave.browser", .create), ("org.mozilla.firefox", .create),
         ("com.microsoft.edgemac", .create), ("com.apple.finder", .create),
         ("com.apple.terminal", .create):
        return Shortcut(kVK_ANSI_T)
    case ("com.google.chrome", .previousTab), ("org.mozilla.firefox", .previousTab):
        return Shortcut(kVK_LeftArrow, [.maskCommand, .maskAlternate])
    case ("com.google.chrome", .nextTab), ("org.mozilla.firefox", .nextTab):
        return Shortcut(kVK_RightArrow, [.maskCommand, .maskAlternate])
    case ("com.apple.safari", .back), ("com.apple.finder", .back),
         ("com.microsoft.edgemac", .back), ("com.google.chrome", .back):
        return Shortcut(kVK_ANSI_LeftBracket)
    case ("com.apple.safari", .forward), ("com.apple.finder", .forward),
         ("com.microsoft.edgemac", .forward), ("com.google.chrome", .forward):
        return Shortcut(kVK_ANSI_RightBracket)
    case ("com.microsoft.vscode", .back):
        return Shortcut(kVK_ANSI_Minus, .maskControl)
    case ("com.microsoft.vscode", .forward):
        return Shortcut(kVK_ANSI_Minus, [.maskControl, .maskShift])
    case ("com.apple.safari", .find), ("com.apple.finder", .find),
         ("com.apple.terminal", .find), ("com.apple.textedit", .find),
         ("com.microsoft.edgemac", .find), ("com.google.chrome", .find),
         ("com.microsoft.vscode", .find), ("org.mozilla.firefox", .find):
        return Shortcut(kVK_ANSI_F)
    case (_, .previousTab), (_, .nextTab):
        switch id {
        case "com.apple.safari", "com.brave.browser", "com.apple.finder", "com.microsoft.edgemac",
             "com.apple.terminal", "com.microsoft.vscode", "com.todesktop.230313mzl4w4u92",
             "com.vscodium":
            return Shortcut(kVK_Tab, intent == .previousTab ? [.maskControl, .maskShift] : .maskControl)
        default:
            return nil
        }
    default:
        return nil
    }
}

func send(_ shortcut: Shortcut, pid: pid_t? = nil) {
    guard let down = CGEvent(keyboardEventSource: nil, virtualKey: shortcut.virtualKey, keyDown: true),
          let up = CGEvent(keyboardEventSource: nil, virtualKey: shortcut.virtualKey, keyDown: false)
    else { return }
    down.flags = shortcut.flags
    up.flags = shortcut.flags
    if let pid = pid {
        down.postToPid(pid)
        up.postToPid(pid)
    } else {
        down.post(tap: .cghidEventTap)
        up.post(tap: .cghidEventTap)
    }
}

// Access these snapshots only on the main run loop. Scanning coalesces repeated focus changes.
var snapshot: MenuSnapshot?
var scanRunning = false
var lastScanPID: pid_t = 0
var lastScanTime: TimeInterval = 0
var actionRunning = false

func refresh() {
    guard mouse || tabs, let app = workspace.frontmostApplication, eligibleApplication(app)
    else { snapshot = nil; return }
    let pid = app.processIdentifier
    if snapshot?.pid != pid { snapshot = nil }
    let now = ProcessInfo.processInfo.systemUptime
    guard !scanRunning, pid != lastScanPID || now - lastScanTime >= 2 else { return }
    scanRunning = true
    lastScanPID = pid
    lastScanTime = now
    discovery.async {
        let result = scanMenus(pid)
        DispatchQueue.main.async {
            scanRunning = false
            if workspace.frontmostApplication?.processIdentifier == pid { snapshot = result }
        }
    }
}

func dispatch(_ intent: Intent, snapshot target: MenuSnapshot, id: String) -> Bool {
    let command = target.choices[intent]
    let shortcut = preset(intent, id: id)
    guard command != nil || shortcut != nil else { return false }
    // Do not enqueue a backlog of delayed actions during scroll.
    guard !actionRunning else { return true }
    actionRunning = true
    let expiry = ProcessInfo.processInfo.systemUptime + 0.23
    actions.async {
        defer { DispatchQueue.main.async { actionRunning = false } }
        guard let app = element(system, kAXFocusedApplicationAttribute) else { return }
        var pid: pid_t = 0
        guard AXUIElementGetPid(app, &pid) == .success, pid == target.pid,
              let window = element(app, kAXFocusedWindowAttribute), CFEqual(window, target.window),
              !secureFocus()
        else { return }
        if let command = command {
            guard attribute(command.item, kAXTitleAttribute) as? String == command.title,
                  (attribute(command.item, kAXEnabledAttribute) as? NSNumber)?.boolValue == true,
                  ProcessInfo.processInfo.systemUptime < expiry,
                  let current = element(system, kAXFocusedApplicationAttribute), CFEqual(current, app),
                  let focused = element(current, kAXFocusedWindowAttribute), CFEqual(focused, target.window),
                  ProcessInfo.processInfo.systemUptime < expiry
            else { return }
            AXUIElementPerformAction(command.item, kAXPressAction as CFString)
        } else if let shortcut = shortcut, ProcessInfo.processInfo.systemUptime < expiry,
                  let current = element(system, kAXFocusedApplicationAttribute), CFEqual(current, app),
                  let focused = element(current, kAXFocusedWindowAttribute), CFEqual(focused, target.window),
                  ProcessInfo.processInfo.systemUptime < expiry {
            send(shortcut, pid: pid)
        }
    }
    return true
}

func ownsPoint(_ point: CGPoint, pid: pid_t) -> Bool {
    guard let windows = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]]
    else { return false }
    for info in windows {
        guard let rect = info[kCGWindowBounds as String] as? [String: Any],
              let bounds = CGRect(dictionaryRepresentation: rect as CFDictionary), bounds.contains(point)
        else { continue }
        return info[kCGWindowLayer as String] as? Int == 0 && info[kCGWindowOwnerPID as String] as? Int32 == pid
    }
    return false
}

struct Capture {
    let snapshot: MenuSnapshot
    let bundleID: String
    let down: CGEvent
    var stroke: Stroke
}

var held: Capture?
var lastScroll: UInt64 = 0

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
        guard mods.isEmpty, let app = workspace.frontmostApplication, eligibleApplication(app),
              let target = snapshot, target.pid == app.processIdentifier,
              let id = app.bundleIdentifier?.lowercased(),
              !target.choices.isEmpty || preset(.create, id: id) != nil,
              target.bounds.contains(event.location),
              ownsPoint(event.location, pid: target.pid), let copy = event.copy()
        else { return pass }
        held = Capture(snapshot: target, bundleID: id, down: copy, stroke: Stroke(origin: event.location))
        lastScroll = 0
        return nil
    }
    if var capture = held {
        if workspace.frontmostApplication?.processIdentifier != capture.snapshot.pid ||
           !mods.isEmpty || kind == .leftMouseDown || kind == .otherMouseDown {
            capture.stroke.cancelled = true
        }
        if kind == .rightMouseUp {
            held = nil
            switch capture.stroke.release(event.location) {
            case .click:
                capture.down.tapPostEvent(tap: proxy)
                return pass
            case .invoke(let intent):
                _ = dispatch(intent, snapshot: capture.snapshot, id: capture.bundleID)
            case .cancel: break
            }
            return nil
        }
        if kind == .rightMouseDragged {
            capture.stroke.track(event.location)
            held = capture
            return nil
        }
        if kind == .scrollWheel {
            capture.stroke.scrolled = true
            held = capture
            guard !capture.stroke.cancelled, !capture.stroke.moved else { return nil }
        } else {
            held = capture
            return pass
        }
    }
    guard kind == .scrollWheel else { return pass }
    let pixels = event.getIntegerValueField(.scrollWheelEventPointDeltaAxis1)
    let delta = pixels == 0 ? event.getIntegerValueField(.scrollWheelEventDeltaAxis1) : pixels
    guard delta != 0 else { return pass }
    let intent: Intent = delta > 0 ? .previousTab : .nextTab
    let isMomentum = event.getIntegerValueField(.scrollWheelEventMomentumPhase) != 0
    if let capture = held {
        guard capture.snapshot.choices[intent] != nil || preset(intent, id: capture.bundleID) != nil
        else { return pass }
        if !isMomentum && event.timestamp &- lastScroll >= 110_000_000 {
            lastScroll = event.timestamp
            _ = dispatch(intent, snapshot: capture.snapshot, id: capture.bundleID)
        }
        return nil
    }
    if mods == .maskCommand {
        if !isMomentum && event.timestamp &- lastScroll >= 110_000_000 {
            lastScroll = event.timestamp
            send(Shortcut(kVK_Tab, delta > 0 ? [.maskCommand, .maskShift] : .maskCommand))
        }
        return nil
    }
    if tabs && mods == .maskControl, let target = snapshot,
       let app = workspace.frontmostApplication, app.processIdentifier == target.pid,
       let id = app.bundleIdentifier?.lowercased(),
       target.choices[intent] != nil || preset(intent, id: id) != nil {
        if !isMomentum && event.timestamp &- lastScroll >= 110_000_000 {
            lastScroll = event.timestamp
            _ = dispatch(intent, snapshot: target, id: id)
        }
        return nil
    }
    return pass
}

var events: [CGEventType] = [.scrollWheel]
if mouse { events += [.rightMouseDown, .rightMouseDragged, .rightMouseUp, .leftMouseDown, .otherMouseDown] }
let mask = events.reduce(CGEventMask(0)) { $0 | (CGEventMask(1) << $1.rawValue) }
guard AXIsProcessTrusted(),
      let tap = CGEvent.tapCreate(tap: .cgSessionEventTap, place: .headInsertEventTap,
        options: .defaultTap, eventsOfInterest: mask, callback: handle, userInfo: nil),
      let source = CFMachPortCreateRunLoopSource(nil, tap, 0)
else {
    print("Flick needs Accessibility permission. Open System Settings > Privacy & Security > Accessibility.")
    exit(1)
}
let observer = workspace.notificationCenter.addObserver(forName: NSWorkspace.didActivateApplicationNotification,
                                                        object: nil, queue: .main) { _ in
    if held != nil { held?.stroke.cancelled = true }
    refresh()
}
let timer = Timer(timeInterval: 0.6, repeats: true) { _ in refresh() }
if mouse || tabs { RunLoop.main.add(timer, forMode: .common) }
refresh()
CFRunLoopAddSource(CFRunLoopGetCurrent(), source, .commonModes)
CGEvent.tapEnable(tap: tap, enable: true)
print("Command + wheel switches apps. Press Ctrl+C to quit.")
if mouse { print("Hold right to drag or scroll through supported app commands.") }
CFRunLoopRun()
timer.invalidate()
workspace.notificationCenter.removeObserver(observer)
CGEvent.tapEnable(tap: tap, enable: false)
