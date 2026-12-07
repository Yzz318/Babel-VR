import Foundation
import AVFoundation
import AppKit
let asset = AVURLAsset(url:URL(fileURLWithPath:CommandLine.arguments[1]))
let generator = AVAssetImageGenerator(asset:asset)
generator.appliesPreferredTrackTransform=true
let image=try generator.copyCGImage(at:CMTime(seconds:7.5,preferredTimescale:600),actualTime:nil)
let rep=NSBitmapImageRep(cgImage:image)
try rep.representation(using:.png,properties:[:])!.write(to:URL(fileURLWithPath:CommandLine.arguments[2]))
print("Duration: \(CMTimeGetSeconds(asset.duration)) seconds; decoded image: \(image.width)x\(image.height)")
