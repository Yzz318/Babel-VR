import Foundation
import AVFoundation
import AppKit
import CoreText
let args = CommandLine.arguments
let directory = args[1], output = args[2]
let fps: Int32 = 24
let frames = try FileManager.default.contentsOfDirectory(atPath: directory).filter { $0.hasPrefix("frame_") && $0.hasSuffix(".png") }.sorted()
let stateLines = try String(contentsOfFile: directory + "/frame-states.csv", encoding: .utf8).split(separator: "\n").dropFirst()
let occupied = stateLines.map { String($0).split(separator: ",")[2] == "1" }
let url = URL(fileURLWithPath: output)
if FileManager.default.fileExists(atPath: output) { try FileManager.default.removeItem(at: url) }
let writer = try AVAssetWriter(outputURL: url, fileType: .mp4)
let input = AVAssetWriterInput(mediaType: .video, outputSettings: [AVVideoCodecKey: AVVideoCodecType.h264, AVVideoWidthKey: 1280, AVVideoHeightKey: 720, AVVideoCompressionPropertiesKey: [AVVideoAverageBitRateKey: 6000000]])
input.expectsMediaDataInRealTime = false
let attributes: [String:Any] = [kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32ARGB, kCVPixelBufferWidthKey as String:1280,kCVPixelBufferHeightKey as String:720,kCVPixelBufferCGImageCompatibilityKey as String:true,kCVPixelBufferCGBitmapContextCompatibilityKey as String:true]
let adapter = AVAssetWriterInputPixelBufferAdaptor(assetWriterInput: input, sourcePixelBufferAttributes: attributes)
writer.add(input)
writer.startWriting(); writer.startSession(atSourceTime: .zero)
for (index,file) in frames.enumerated() {
    while !input.isReadyForMoreMediaData { Thread.sleep(forTimeInterval:0.002) }
    try autoreleasepool {
        let data = try Data(contentsOf: URL(fileURLWithPath:directory).appendingPathComponent(file))
        let image = NSImage(data:data)!
        var rect = CGRect(x:0,y:0,width:1280,height:720)
        let cg = image.cgImage(forProposedRect:&rect,context:nil,hints:nil)!
        var buffer:CVPixelBuffer?
        CVPixelBufferPoolCreatePixelBuffer(kCFAllocatorDefault,adapter.pixelBufferPool!,&buffer)
        CVPixelBufferLockBaseAddress(buffer!,[])
        let context=CGContext(data:CVPixelBufferGetBaseAddress(buffer!),width:1280,height:720,bitsPerComponent:8,bytesPerRow:CVPixelBufferGetBytesPerRow(buffer!),space:CGColorSpaceCreateDeviceRGB(),bitmapInfo:CGImageAlphaInfo.noneSkipFirst.rawValue)!
        context.draw(cg,in:CGRect(x:0,y:0,width:1280,height:720))
        func caption(_ text: String, _ x: CGFloat, _ y: CGFloat, _ size: CGFloat, _ color: CGColor) {
            let font = CTFontCreateWithName("HelveticaNeue-Medium" as CFString, size, nil)
            let attr = NSAttributedString(string:text,attributes:[NSAttributedString.Key(kCTFontAttributeName as String):font,NSAttributedString.Key(kCTForegroundColorAttributeName as String):color])
            context.textPosition=CGPoint(x:x,y:y)
            CTLineDraw(CTLineCreateWithAttributedString(attr),context)
        }
        context.setFillColor(CGColor(red:0.025,green:0.045,blue:0.065,alpha:0.94))
        context.fill(CGRect(x:0,y:664,width:1280,height:56))
        context.fill(CGRect(x:0,y:0,width:1280,height:64))
        caption("25204726   ZHUANG RONGZHAO",28,682,25,CGColor(gray:1,alpha:1))
        caption("XR FIRST-PERSON DEMO",870,684,19,CGColor(red:0.65,green:0.8,blue:0.85,alpha:1))
        let on = index < occupied.count && occupied[index]
        let phase = on ? "INSIDE ZONE  /  LIGHTS ON" : index < 228 ? "OUTSIDE ZONE  /  LIGHTS OFF" : "LEFT ZONE  /  LIGHTS OFF"
        let color = on ? CGColor(red:1,green:0.76,blue:0.35,alpha:1) : CGColor(red:0.4,green:0.84,blue:0.88,alpha:1)
        caption(phase,28,25,26,color)
        caption("Simulated headset + controllers",880,28,18,CGColor(gray:0.85,alpha:1))
        CVPixelBufferUnlockBaseAddress(buffer!,[])
        if !adapter.append(buffer!,withPresentationTime:CMTime(value:Int64(index),timescale:fps)) { throw writer.error! }
    }
}
input.markAsFinished()
let sem = DispatchSemaphore(value:0)
writer.finishWriting { sem.signal() }
sem.wait()
if writer.status != .completed { throw writer.error! }
print("Encoded \(frames.count) frames at \(fps) fps: \(output)")
