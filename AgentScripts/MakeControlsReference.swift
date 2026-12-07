// Run with: swift AgentScripts/MakeControlsReference.swift
import AppKit
import ImageIO
import UniformTypeIdentifiers

let root = URL(fileURLWithPath: #filePath).standardizedFileURL
    .deletingLastPathComponent().deletingLastPathComponent()
let art = root.appendingPathComponent("Assets/BabelBlockout/UI")
let output = root.appendingPathComponent("Design/Babel_Blockout/ControlsUI/Quest_Controls_Reference_zh.png")
let width = 2400
let height = 1660
let canvas = CGRect(x: 0, y: 0, width: width, height: height)

func color(_ rgb: UInt32) -> NSColor {
    NSColor(srgbRed: CGFloat((rgb >> 16) & 255) / 255,
            green: CGFloat((rgb >> 8) & 255) / 255,
            blue: CGFloat(rgb & 255) / 255, alpha: 1)
}

let body = color(0x36362b)
let ink = color(0x572f21)
let cream = color(0xfff1ce)
let context = CGContext(data: nil, width: width, height: height, bitsPerComponent: 8,
                        bytesPerRow: 0, space: CGColorSpace(name: CGColorSpace.sRGB)!,
                        bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
context.translateBy(x: 0, y: CGFloat(height))
context.scaleBy(x: 1, y: -1)
context.interpolationQuality = .high
let graphics = NSGraphicsContext(cgContext: context, flipped: true)

func font(_ size: CGFloat, bold: Bool) -> NSFont {
    NSFont(name: bold ? "PingFangTC-Semibold" : "PingFangTC-Regular", size: size)!
}

func label(_ value: String, _ x: CGFloat, _ y: CGFloat, _ size: CGFloat,
           bold: Bool = false, tint: NSColor = body, width: CGFloat = 600,
           centered: Bool = false) {
    let string = NSAttributedString(string: value, attributes: [
        .font: font(size, bold: bold), .foregroundColor: tint
    ])
    let measured = string.size()
    precondition(measured.width <= width, "Text exceeds its column: \(value)")
    let left = centered ? x + (width - measured.width) / 2 : x
    precondition(left >= 0 && left + measured.width <= canvas.width &&
                 y >= 0 && y + measured.height <= canvas.height, "Text exceeds the canvas: \(value)")
    string.draw(at: CGPoint(x: left, y: y))
}

func line(_ points: [CGPoint], _ tint: NSColor, width: CGFloat = 3) {
    context.beginPath()
    context.addLines(between: points)
    context.setStrokeColor(tint.cgColor)
    context.setLineWidth(width)
    context.setLineJoin(.round)
    context.setLineCap(.round)
    context.strokePath()
}

func point(_ x: CGFloat, _ y: CGFloat) -> CGPoint { CGPoint(x: x, y: y) }

func leader(_ points: [CGPoint]) {
    line(points, ink, width: 3)
}

func drawArt(_ name: String, in rect: CGRect, mirrored: Bool = false) {
    let image = NSImage(contentsOf: art.appendingPathComponent(name))!
    context.saveGState()
    if mirrored {
        context.translateBy(x: rect.minX + rect.maxX, y: 0)
        context.scaleBy(x: -1, y: 1)
    }
    image.draw(in: rect, from: .zero, operation: .sourceOver, fraction: 1, respectFlipped: true, hints: nil)
    context.restoreGState()
}

NSGraphicsContext.saveGraphicsState()
NSGraphicsContext.current = graphics
context.setFillColor(color(0x44352a).cgColor)
context.fill(canvas)
drawArt("Guide Notebook Paper.png", in: CGRect(x: 2, y: -20, width: 2396, height: 1112))
drawArt("Guide Notebook Paper.png", in: CGRect(x: 50, y: 1048, width: 2300, height: 622))

label("Controls", 136, 68, 76, width: 430)
label("Babel｜Quest 手柄操作", 1670, 83, 43, width: 595)
label("Meta Quest 3 Touch Plus", 1670, 155, 30, width: 595)
label("通用操作", 140, 178, 43, tint: ink, width: 400)

let left = CGRect(x: 641, y: 285, width: 435, height: 580)
let right = CGRect(x: 1105, y: 285, width: 435, height: 580)
drawArt("Quest Touch Plus Paper.png", in: left, mirrored: true)
drawArt("Quest Touch Plus Paper.png", in: right)

func button(_ rect: CGRect, _ x: CGFloat, _ y: CGFloat) -> CGPoint {
    point(rect.minX + rect.width * (rect == left ? 1 - x : x), rect.minY + rect.height * y)
}

// Leave the letter visible by starting the face-button leader at its rim.
func face(_ letter: String, at center: CGPoint) {
    let size: CGFloat = 29
    let h = (letter as NSString).size(withAttributes: [.font: font(size, bold: true)]).height
    label(letter, center.x - 30, center.y - h / 2, size, bold: true, tint: cream,
          width: 60, centered: true)
}

func entry(_ heading: String, atX x: CGFloat, y: CGFloat, lines: [String], width: CGFloat) {
    label(heading, x, y, 42, bold: true, tint: ink, width: width)
    for (row, description) in lines.enumerated() {
        label(description, x, y + 60 + CGFloat(row) * 50, 36, width: width)
    }
}

let xButton = button(left, 0.524, 0.260)
let yButton = button(left, 0.352, 0.196)
let aButton = button(right, 0.524, 0.260)
let bButton = button(right, 0.352, 0.196)
face("X", at: xButton)
face("Y", at: yButton)
face("A", at: aButton)
face("B", at: bButton)

label("左手", left.minX, 218, 33, tint: ink, width: left.width, centered: true)
label("右手", right.minX, 218, 33, tint: ink, width: right.width, centered: true)

leader([button(left, 0.502, 0.117), point(648, 317), point(310, 317)])
entry("左搖桿", atX: 140, y: 285, lines: ["朝視線方向移動。"], width: 490)

let fork = point(654, 493)
leader([point(xButton.x - 14, xButton.y + 13), point(805, 468), fork, point(379, 493)])
leader([point(yButton.x - 18, yButton.y + 6), point(830, 408), point(766, 402), fork])
entry("X 鍵、Y 鍵", atX: 140, y: 461, lines: ["未使用。"], width: 490)

leader([button(left, 0.563, 0.558), point(647, 660), point(314, 660)])
entry("左握鍵", atX: 140, y: 628,
      lines: ["射線對準後，按同手握鍵選取", "A3 石板、REPLAY / HINT", "紙偶頁籤或結局牌上的", "NEW GAME。"], width: 505)

leader([button(right, 0.502, 0.117), point(1604, 286), point(1640, 286)])
entry("右搖桿", atX: 1670, y: 254,
      lines: ["左右撥動，每次轉向 45°。", "往後拉，轉身 180°。", "前推瞄準有效落點，放開傳送。"], width: 610)

leader([point(bButton.x + 17, bButton.y + 6), point(1410, 408), point(1604, 543), point(1640, 543)])
entry("B 鍵", atX: 1670, y: 511, lines: ["在 A2 射擊區重試。"], width: 610)
leader([point(aButton.x + 13, aButton.y + 12), point(1381, 473), point(1604, 684), point(1640, 684)])
entry("A 鍵", atX: 1670, y: 652, lines: ["跳躍。"], width: 610)
leader([button(right, 0.563, 0.558), point(1604, 833), point(1640, 833)])
entry("右握鍵", atX: 1670, y: 801, lines: ["射線選取，也可取消傳送瞄準。"], width: 610)

// The index triggers are visible under the inner edges of the controller heads.
let triggerMid = (left.maxX + right.minX) / 2
leader([button(left, 0.091, 0.338), point(triggerMid - 26, 551), point(triggerMid - 26, 616)])
leader([button(right, 0.091, 0.338), point(triggerMid + 26, 551), point(triggerMid + 26, 616)])
label("左右扳機", triggerMid - 176, 625, 42, bold: true, tint: ink, width: 352, centered: true)
label("點按 UI 按鈕", triggerMid - 176, 685, 36, width: 352, centered: true)
label("A2 拉弦、射箭", triggerMid - 176, 735, 36, width: 352, centered: true)

label("不用按鍵", 140, 949, 39, bold: true, tint: ink, width: 200)
label("走進拾取範圍，就會自動取得碎片或鑰匙。", 362, 952, 36, width: 1430)

label("試煉專屬", 155, 1115, 49, tint: ink, width: 480)
entry("A1 熔岩九柱", atX: 155, y: 1223,
      lines: ["短按右手 A 鍵飛躍。", "按住 A 鍵滑翔，", "最長 0.55 秒。"], width: 425)
entry("A2 射箭", atX: 623, y: 1223,
      lines: ["任一手靠近弓架，按住握鍵拿弓。", "另一手靠近弓弦，按住扳機後拉，震動隨拉力增強。", "放開扳機射箭。鬆開持弓手的握鍵，弓會歸位。", "在射擊區按右手 B 鍵重置三輪，保留已取得的碎片。"], width: 1006)
entry("A3 符文", atX: 1682, y: 1223,
      lines: ["用左搖桿連續行走。", "射線對準石板後按握鍵選取。"], width: 560)
entry("塔內迷宮", atX: 1682, y: 1435, lines: ["用左搖桿連續行走。"], width: 560)

NSGraphicsContext.restoreGraphicsState()
let png = CGImageDestinationCreateWithURL(output as CFURL, UTType.png.identifier as CFString, 1, nil)!
CGImageDestinationAddImage(png, context.makeImage()!, nil)
precondition(CGImageDestinationFinalize(png), "Could not write the PNG")
print(output.path)
