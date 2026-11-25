// Light haptic tap for Pip & Hop (called from Assets/Scripts/Game/Haptics.cs).
#import <UIKit/UIKit.h>

extern "C" void PipHopHapticLight(void) {
    static UIImpactFeedbackGenerator *generator = nil;
    dispatch_async(dispatch_get_main_queue(), ^{
        if (generator == nil) {
            generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
        }
        [generator impactOccurred];
        [generator prepare];
    });
}
