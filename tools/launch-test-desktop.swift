// macOS half of tools/launch-test-desktop.sh: lists an app's windows, and sends it clicks and keys, as a user would.
//
//   windows <pid>            one "x y width height" line per window on screen, front to back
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

switch (arguments.first, numbers.count) {
case ("windows", 1):
    let options: CGWindowListOption = [.optionOnScreenOnly, .excludeDesktopElements]
    let windows = CGWindowListCopyWindowInfo(options, kCGNullWindowID) as? [[String: Any]] ?? []
    for window in windows {
        guard window[kCGWindowOwnerPID as String] as? Int == Int(numbers[0]),
              window[kCGWindowLayer as String] as? Int == 0, // not the menus nor the tooltips
              let bounds = window[kCGWindowBounds as String] as? NSDictionary,
              let frame = CGRect(dictionaryRepresentation: bounds as CFDictionary) else { continue }
        print(Int(frame.minX), Int(frame.minY), Int(frame.width), Int(frame.height))
    }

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
    fail("Usage: windows <pid> | doubleclick <x> <y> | key <code>")
}
