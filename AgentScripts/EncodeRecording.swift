import Foundation
import AVFoundation
import AppKit
let args = CommandLine.arguments
let directory = args[1], output = args[2]
let fps: Int32 = 24
let frames = try FileManager.default.contentsOfDirectory(atPath: directory).filter { $0.hasPrefix("frame_") && $0.hasSuffix(".png") }.sorted()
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
