// macOS half of tools/launch-test-desktop.sh: lists an app's windows, and sends it clicks and keys, as a user would.
//
//   windows <pid>            one "x y width height" line per window on screen, front to back
//   splash <pid>             waits up to 10 s for the splash: the app's window that floats above the others
//   doubleclick <x> <y>      in screen points, from the top left
//   key <code>               a virtual key code (36 Return, 53 Escape, 123 Left arrow)
import CoreGraphics
import Foundation

func fail(_ message: String) -> Never {
    FileHandle.standardError.write(Data((message + "\n").utf8))
    exit(1)
}

func post(_ event: CGEvent?) {
    guard let event else { fail("Can't create the event.") }
    event.post(tap: .cghidEventTap)
    usleep(40_000)
}

let arguments = Array(CommandLine.arguments.dropFirst())
let numbers = arguments.dropFirst().compactMap(Double.init)

/// The frames of the app's windows on screen, front to back, among those whose level is accepted.
func frames(of pid: Int, onLevel accepts: (Int) -> Bool) -> [CGRect] {
    let options: CGWindowListOption = [.optionOnScreenOnly, .excludeDesktopElements]
    let windows = CGWindowListCopyWindowInfo(options, kCGNullWindowID) as? [[String: Any]] ?? []
    return windows.compactMap { window in
        guard window[kCGWindowOwnerPID as String] as? Int == pid,
              let level = window[kCGWindowLayer as String] as? Int, accepts(level),
              let bounds = window[kCGWindowBounds as String] as? NSDictionary else { return nil }
        return CGRect(dictionaryRepresentation: bounds as CFDictionary)
    }
}

func show(_ frame: CGRect) {
    print(Int(frame.minX), Int(frame.minY), Int(frame.width), Int(frame.height))
}

switch (arguments.first, numbers.count) {
case ("windows", 1):
    frames(of: Int(numbers[0]), onLevel: { $0 == 0 }).forEach(show) // not the menus nor the tooltips

case ("splash", 1):
    let floating = Int(CGWindowLevelForKey(.floatingWindow))
    let deadline = Date().addingTimeInterval(10)
    while Date() < deadline {
        if let splash = frames(of: Int(numbers[0]), onLevel: { $0 == floating }).first {
            show(splash)
            exit(0)
        }
        usleep(50_000)
    }
    fail("No splash.")

case ("doubleclick", 2):
    guard CGPreflightPostEventAccess() else { fail("This session may not send clicks (Accessibility permission).") }
    let point = CGPoint(x: numbers[0], y: numbers[1])
    post(CGEvent(mouseEventSource: nil, mouseType: .mouseMoved, mouseCursorPosition: point, mouseButton: .left))
    for click in 1...2 {
        for type in [CGEventType.leftMouseDown, .leftMouseUp] {
            let event = CGEvent(mouseEventSource: nil, mouseType: type, mouseCursorPosition: point, mouseButton: .left)
            event?.setIntegerValueField(.mouseEventClickState, value: Int64(click))
            post(event)
        }
    }

case ("key", 1):
    guard CGPreflightPostEventAccess() else { fail("This session may not send keys (Accessibility permission).") }
    for down in [true, false] {
        post(CGEvent(keyboardEventSource: nil, virtualKey: CGKeyCode(numbers[0]), keyDown: down))
    }

default:
    fail("Usage: windows <pid> | splash <pid> | doubleclick <x> <y> | key <code>")
}
