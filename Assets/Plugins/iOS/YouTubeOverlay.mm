#import <UIKit/UIKit.h>
#import <WebKit/WebKit.h>

extern UIViewController *UnityGetGLViewController(void);

@interface CardboardXRYouTubeBridge : NSObject
+ (void)closePlayer;
+ (void)closeTapped;
@end

static WKWebView *s_Player = nil;
static UIButton *s_Close = nil;

@implementation CardboardXRYouTubeBridge
+ (void)closePlayer
{
    [s_Player stopLoading];
    [s_Player removeFromSuperview];
    [s_Close removeFromSuperview];
    s_Player = nil;
    s_Close = nil;
}

+ (void)closeTapped
{
    [self closePlayer];
}
@end

extern "C" void CardboardXR_OpenYouTube(const char *url)
{
    if (url == NULL) return;
    NSString *address = [NSString stringWithUTF8String:url];
    dispatch_async(dispatch_get_main_queue(), ^{
        [CardboardXRYouTubeBridge closePlayer];
        UIViewController *controller = UnityGetGLViewController();
        WKWebViewConfiguration *configuration = [[WKWebViewConfiguration alloc] init];
        configuration.allowsInlineMediaPlayback = YES;
        configuration.mediaTypesRequiringUserActionForPlayback = WKAudiovisualMediaTypeNone;
        s_Player = [[WKWebView alloc] initWithFrame:controller.view.bounds configuration:configuration];
        s_Player.autoresizingMask = UIViewAutoresizingFlexibleWidth | UIViewAutoresizingFlexibleHeight;
        s_Player.backgroundColor = UIColor.blackColor;
        s_Player.opaque = YES;
        [controller.view addSubview:s_Player];
        [s_Player loadRequest:[NSURLRequest requestWithURL:[NSURL URLWithString:address]]];

        s_Close = [UIButton buttonWithType:UIButtonTypeSystem];
        s_Close.frame = CGRectMake(controller.view.bounds.size.width - 64.0, 44.0, 48.0, 48.0);
        s_Close.autoresizingMask = UIViewAutoresizingFlexibleLeftMargin | UIViewAutoresizingFlexibleBottomMargin;
        s_Close.backgroundColor = [UIColor colorWithWhite:0.05 alpha:0.85];
        s_Close.layer.cornerRadius = 24.0;
        [s_Close setTitle:@"×" forState:UIControlStateNormal];
        [s_Close setTitleColor:UIColor.whiteColor forState:UIControlStateNormal];
        s_Close.titleLabel.font = [UIFont systemFontOfSize:34.0 weight:UIFontWeightRegular];
        [s_Close addTarget:CardboardXRYouTubeBridge.class action:@selector(closeTapped) forControlEvents:UIControlEventTouchUpInside];
        [controller.view addSubview:s_Close];
    });
}

extern "C" void CardboardXR_CloseYouTube(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{ [CardboardXRYouTubeBridge closePlayer]; });
}
